using Agent.Backend.Configuration;
using Agent.Backend.Models;
using Agent.Backend.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace Agent.Backend.Services;

/// <summary>
/// Service responsible for executing approved proposals and tracking execution.
/// Acts as a gatekeeper to ensure safe execution with metrics capture.
/// </summary>
public interface IGatekeeperService
{
    Task<ExecutionResult> ExecuteProposalAsync(int proposalId, CancellationToken cancellationToken = default);
    Task<bool> ValidateProposalAsync(int proposalId);
}

public class GatekeeperService : IGatekeeperService
{
    private readonly IPendingActionsRepository _proposalRepository;
    private readonly IExecutionLogRepository _executionLogRepository;
    private readonly IPerformanceMetricsRepository _metricsRepository;
    private readonly IAgentThoughtsRepository _thoughtsRepository;
    private readonly DatabaseOptions _dbOptions;
    private readonly ILogger<GatekeeperService> _logger;

    public GatekeeperService(
        IPendingActionsRepository proposalRepository,
        IExecutionLogRepository executionLogRepository,
        IPerformanceMetricsRepository metricsRepository,
        IAgentThoughtsRepository thoughtsRepository,
        IOptions<DatabaseOptions> dbOptions,
        ILogger<GatekeeperService> logger)
    {
        _proposalRepository = proposalRepository;
        _executionLogRepository = executionLogRepository;
        _metricsRepository = metricsRepository;
        _thoughtsRepository = thoughtsRepository;
        _dbOptions = dbOptions.Value;
        _logger = logger;
    }

    public async Task<bool> ValidateProposalAsync(int proposalId)
    {
        var proposal = await _proposalRepository.GetByIdAsync(proposalId);

        if (proposal == null)
        {
            _logger.LogWarning("Proposal {ProposalId} not found", proposalId);
            return false;
        }

        if (proposal.Status != ProposalStatus.Approved)
        {
            _logger.LogWarning("Proposal {ProposalId} is not in approved status: {Status}", proposalId, proposal.Status);
            return false;
        }

        // Additional safety checks
        if (string.IsNullOrWhiteSpace(proposal.TsqlCode))
        {
            _logger.LogError("Proposal {ProposalId} has empty TSQL code", proposalId);
            return false;
        }

        if (string.IsNullOrWhiteSpace(proposal.RollbackSql))
        {
            _logger.LogError("Proposal {ProposalId} has no rollback SQL", proposalId);
            return false;
        }

        return true;
    }

    public async Task<ExecutionResult> ExecuteProposalAsync(int proposalId, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;

        try
        {
            // Validate proposal
            if (!await ValidateProposalAsync(proposalId))
            {
                return new ExecutionResult
                {
                    Success = false,
                    ErrorMessage = "Proposal validation failed"
                };
            }

            var proposal = (await _proposalRepository.GetByIdAsync(proposalId))!;

            _logger.LogInformation("Starting execution of proposal {ProposalId}", proposalId);

            // Log agent thought
            await _thoughtsRepository.CreateAsync(new AgentThought
            {
                ProposalId = proposalId,
                AgentName = AgentName.Orchestrator,
                ThoughtType = ThoughtType.Action,
                Content = $"Gatekeeper executing proposal {proposalId}: {proposal.TsqlCode.Substring(0, Math.Min(100, proposal.TsqlCode.Length))}..."
            });

            // Capture baseline metrics BEFORE execution
            await CaptureBaselineMetricsAsync(proposalId, proposal.TargetQuery);

            // Create execution log entry
            var executionLog = new ExecutionLog
            {
                ProposalId = proposalId,
                Phase = ExecutionPhase.Proposal,
                TsqlExecuted = proposal.TsqlCode,
                StartedAt = startTime,
                ExecutedBy = "GatekeeperService",
                ServerName = Environment.MachineName,
                DatabaseName = GetDatabaseName(_dbOptions.Production)
            };

            var logId = await _executionLogRepository.CreateAsync(executionLog);

            // Execute the TSQL
            int rowsAffected = 0;
            var executionStart = DateTime.UtcNow;

            try
            {
                using var connection = new SqlConnection(_dbOptions.Production);
                await connection.OpenAsync(cancellationToken);

                using var command = new SqlCommand(proposal.TsqlCode, connection)
                {
                    CommandTimeout = _dbOptions.CommandTimeoutSeconds
                };

                rowsAffected = await command.ExecuteNonQueryAsync(cancellationToken);

                var executionEnd = DateTime.UtcNow;
                var duration = (int)(executionEnd - executionStart).TotalMilliseconds;

                // Update execution log
                await _executionLogRepository.UpdateCompletedAsync(logId, executionEnd, rowsAffected);

                // Mark proposal as executed
                await _proposalRepository.MarkExecutedAsync(proposalId, executionEnd, duration);

                _logger.LogInformation(
                    "Proposal {ProposalId} executed successfully in {DurationMs}ms, {RowsAffected} rows affected",
                    proposalId,
                    duration,
                    rowsAffected);

                // Log success thought
                await _thoughtsRepository.CreateAsync(new AgentThought
                {
                    ProposalId = proposalId,
                    AgentName = AgentName.Orchestrator,
                    ThoughtType = ThoughtType.Action,
                    Content = $"? Execution successful: {rowsAffected} rows affected in {duration}ms"
                });

                return new ExecutionResult
                {
                    Success = true,
                    RowsAffected = rowsAffected,
                    DurationMs = duration,
                    ExecutionLogId = logId
                };
            }
            catch (SqlException sqlEx)
            {
                _logger.LogError(sqlEx, "SQL error executing proposal {ProposalId}", proposalId);

                // Mark execution as failed
                await _executionLogRepository.MarkFailedAsync(logId, sqlEx.Message);

                // Log error thought
                await _thoughtsRepository.CreateAsync(new AgentThought
                {
                    ProposalId = proposalId,
                    AgentName = AgentName.Orchestrator,
                    ThoughtType = ThoughtType.Action,
                    Content = $"? Execution failed: {sqlEx.Message}"
                });

                return new ExecutionResult
                {
                    Success = false,
                    ErrorMessage = sqlEx.Message
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error executing proposal {ProposalId}", proposalId);

            return new ExecutionResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    private async Task CaptureBaselineMetricsAsync(int proposalId, string? targetQuery)
    {
        if (string.IsNullOrWhiteSpace(targetQuery))
        {
            _logger.LogWarning("No target query specified for proposal {ProposalId}, skipping baseline metrics", proposalId);
            return;
        }

        try
        {
            // In a real implementation, you would query DMVs to get current metrics
            // For now, we'll create a placeholder
            var queryId = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(targetQuery)).Substring(0, 32);

            await _metricsRepository.CreateAsync(new PerformanceMetric
            {
                ProposalId = proposalId,
                Phase = MetricPhase.Baseline,
                QueryId = queryId,
                QueryText = targetQuery,
                CpuTimeMs = 0, // Will be populated by actual DMV query
                LogicalReads = 0,
                PhysicalReads = 0,
                DurationMs = 0,
                ExecutionCount = 0,
                CapturedAt = DateTime.UtcNow
            });

            _logger.LogInformation("Baseline metrics captured for proposal {ProposalId}", proposalId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error capturing baseline metrics for proposal {ProposalId}", proposalId);
        }
    }

    private static string GetDatabaseName(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        return builder.InitialCatalog;
    }
}

public class ExecutionResult
{
    public bool Success { get; set; }
    public int? RowsAffected { get; set; }
    public int? DurationMs { get; set; }
    public int? ExecutionLogId { get; set; }
    public string? ErrorMessage { get; set; }
}
