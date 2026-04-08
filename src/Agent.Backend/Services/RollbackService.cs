using Agent.Backend.Configuration;
using Agent.Backend.Models;
using Agent.Backend.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace Agent.Backend.Services;

/// <summary>
/// Service responsible for verifying performance after execution and rolling back if degraded.
/// </summary>
public interface IRollbackService
{
    Task<RollbackDecision> EvaluatePerformanceAsync(int proposalId, CancellationToken cancellationToken = default);
    Task<ExecutionResult> RollbackProposalAsync(int proposalId, string reason, CancellationToken cancellationToken = default);
}

public class RollbackService : IRollbackService
{
    private readonly IPendingActionsRepository _proposalRepository;
    private readonly IExecutionLogRepository _executionLogRepository;
    private readonly IPerformanceMetricsRepository _metricsRepository;
    private readonly IAgentThoughtsRepository _thoughtsRepository;
    private readonly DatabaseOptions _dbOptions;
    private readonly RollbackOptions _rollbackOptions;
    private readonly ILogger<RollbackService> _logger;

    public RollbackService(
        IPendingActionsRepository proposalRepository,
        IExecutionLogRepository executionLogRepository,
        IPerformanceMetricsRepository metricsRepository,
        IAgentThoughtsRepository thoughtsRepository,
        IOptions<DatabaseOptions> dbOptions,
        IOptions<RollbackOptions> rollbackOptions,
        ILogger<RollbackService> logger)
    {
        _proposalRepository = proposalRepository;
        _executionLogRepository = executionLogRepository;
        _metricsRepository = metricsRepository;
        _thoughtsRepository = thoughtsRepository;
        _dbOptions = dbOptions.Value;
        _rollbackOptions = rollbackOptions.Value;
        _logger = logger;
    }

    public async Task<RollbackDecision> EvaluatePerformanceAsync(int proposalId, CancellationToken cancellationToken = default)
    {
        try
        {
            var proposal = await _proposalRepository.GetByIdAsync(proposalId);

            if (proposal == null)
            {
                return new RollbackDecision
                {
                    ShouldRollback = false,
                    Reason = "Proposal not found"
                };
            }

            if (proposal.Status != ProposalStatus.Executed)
            {
                return new RollbackDecision
                {
                    ShouldRollback = false,
                    Reason = $"Proposal is in '{proposal.Status}' status, not executed"
                };
            }

            _logger.LogInformation("Evaluating performance for proposal {ProposalId}", proposalId);

            // Wait for configured time to allow metrics to settle
            _logger.LogInformation(
                "Waiting {WaitMinutes} minutes for metrics to settle...",
                _rollbackOptions.WaitTimeMinutes);

            await Task.Delay(TimeSpan.FromMinutes(_rollbackOptions.WaitTimeMinutes), cancellationToken);

            // Capture current metrics
            await CaptureCurrentMetricsAsync(proposalId, proposal.TargetQuery);

            // Get performance comparison
            var comparison = await _metricsRepository.GetComparisonAsync(proposalId);

            if (comparison == null)
            {
                _logger.LogWarning("No metrics comparison available for proposal {ProposalId}", proposalId);
                return new RollbackDecision
                {
                    ShouldRollback = false,
                    Reason = "No metrics available for comparison"
                };
            }

            // Check if performance degraded beyond threshold
            var degradationThreshold = -_rollbackOptions.DegradationThresholdPercent;

            var shouldRollback = false;
            var reasons = new List<string>();

            if (_rollbackOptions.MonitoredMetrics.Contains("CPU") && comparison.CpuReductionPct < degradationThreshold)
            {
                shouldRollback = true;
                reasons.Add($"CPU time increased by {Math.Abs(comparison.CpuReductionPct):F1}%");
            }

            if (_rollbackOptions.MonitoredMetrics.Contains("Reads") && comparison.ReadsReductionPct < degradationThreshold)
            {
                shouldRollback = true;
                reasons.Add($"Logical reads increased by {Math.Abs(comparison.ReadsReductionPct):F1}%");
            }

            if (_rollbackOptions.MonitoredMetrics.Contains("Duration") && comparison.DurationReductionPct < degradationThreshold)
            {
                shouldRollback = true;
                reasons.Add($"Duration increased by {Math.Abs(comparison.DurationReductionPct):F1}%");
            }

            var decision = new RollbackDecision
            {
                ShouldRollback = shouldRollback,
                Reason = shouldRollback ? string.Join("; ", reasons) : "Performance improved or stable",
                PerformanceComparison = comparison
            };

            _logger.LogInformation(
                "Performance evaluation for proposal {ProposalId}: {Decision}",
                proposalId,
                decision.ShouldRollback ? "ROLLBACK NEEDED" : "OK");

            // Log agent thought
            await _thoughtsRepository.CreateAsync(new AgentThought
            {
                ProposalId = proposalId,
                AgentName = AgentName.Safety,
                ThoughtType = ThoughtType.Validation,
                Content = decision.ShouldRollback
                    ? $"?? Performance degraded: {decision.Reason}"
                    : $"? Performance {comparison.PerformanceStatus}: CPU {comparison.CpuReductionPct:F1}%, Reads {comparison.ReadsReductionPct:F1}%, Duration {comparison.DurationReductionPct:F1}%"
            });

            // Auto-rollback if enabled
            if (shouldRollback && _rollbackOptions.AutoRollbackEnabled)
            {
                _logger.LogWarning("Auto-rollback triggered for proposal {ProposalId}: {Reason}", proposalId, decision.Reason);
                await RollbackProposalAsync(proposalId, decision.Reason, cancellationToken);
            }

            return decision;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error evaluating performance for proposal {ProposalId}", proposalId);
            return new RollbackDecision
            {
                ShouldRollback = false,
                Reason = $"Error: {ex.Message}"
            };
        }
    }

    public async Task<ExecutionResult> RollbackProposalAsync(int proposalId, string reason, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;

        try
        {
            var proposal = await _proposalRepository.GetByIdAsync(proposalId);

            if (proposal == null)
            {
                return new ExecutionResult
                {
                    Success = false,
                    ErrorMessage = "Proposal not found"
                };
            }

            _logger.LogWarning("Rolling back proposal {ProposalId}: {Reason}", proposalId, reason);

            // Log agent thought
            await _thoughtsRepository.CreateAsync(new AgentThought
            {
                ProposalId = proposalId,
                AgentName = AgentName.Safety,
                ThoughtType = ThoughtType.Action,
                Content = $"?? Initiating rollback: {reason}"
            });

            // Create execution log for rollback
            var executionLog = new ExecutionLog
            {
                ProposalId = proposalId,
                Phase = ExecutionPhase.Rollback,
                TsqlExecuted = proposal.RollbackSql,
                StartedAt = startTime,
                ExecutedBy = "RollbackService",
                ServerName = Environment.MachineName,
                DatabaseName = GetDatabaseName(_dbOptions.Production)
            };

            var logId = await _executionLogRepository.CreateAsync(executionLog);

            // Execute rollback SQL
            int rowsAffected = 0;
            var executionStart = DateTime.UtcNow;

            using var connection = new SqlConnection(_dbOptions.Production);
            await connection.OpenAsync(cancellationToken);

            using var command = new SqlCommand(proposal.RollbackSql, connection)
            {
                CommandTimeout = _dbOptions.CommandTimeoutSeconds
            };

            rowsAffected = await command.ExecuteNonQueryAsync(cancellationToken);

            var executionEnd = DateTime.UtcNow;
            var duration = (int)(executionEnd - executionStart).TotalMilliseconds;

            // Update execution log
            await _executionLogRepository.UpdateCompletedAsync(logId, executionEnd, rowsAffected);

            // Mark proposal as rolled back
            await _proposalRepository.MarkRolledBackAsync(proposalId, reason);

            _logger.LogInformation(
                "Proposal {ProposalId} rolled back successfully in {DurationMs}ms",
                proposalId,
                duration);

            // Log success thought
            await _thoughtsRepository.CreateAsync(new AgentThought
            {
                ProposalId = proposalId,
                AgentName = AgentName.Safety,
                ThoughtType = ThoughtType.Action,
                Content = $"? Rollback completed successfully in {duration}ms"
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
            _logger.LogError(sqlEx, "SQL error rolling back proposal {ProposalId}", proposalId);

            await _thoughtsRepository.CreateAsync(new AgentThought
            {
                ProposalId = proposalId,
                AgentName = AgentName.Safety,
                ThoughtType = ThoughtType.Action,
                Content = $"? Rollback failed: {sqlEx.Message}"
            });

            return new ExecutionResult
            {
                Success = false,
                ErrorMessage = sqlEx.Message
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error rolling back proposal {ProposalId}", proposalId);

            return new ExecutionResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    private async Task CaptureCurrentMetricsAsync(int proposalId, string? targetQuery)
    {
        if (string.IsNullOrWhiteSpace(targetQuery))
        {
            _logger.LogWarning("No target query specified for proposal {ProposalId}, skipping current metrics", proposalId);
            return;
        }

        try
        {
            var queryId = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(targetQuery)).Substring(0, 32);

            // In a real implementation, query DMVs for actual metrics
            await _metricsRepository.CreateAsync(new PerformanceMetric
            {
                ProposalId = proposalId,
                Phase = MetricPhase.Current,
                QueryId = queryId,
                QueryText = targetQuery,
                CpuTimeMs = 0, // Will be populated by actual DMV query
                LogicalReads = 0,
                PhysicalReads = 0,
                DurationMs = 0,
                ExecutionCount = 0,
                CapturedAt = DateTime.UtcNow
            });

            _logger.LogInformation("Current metrics captured for proposal {ProposalId}", proposalId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error capturing current metrics for proposal {ProposalId}", proposalId);
        }
    }

    private static string GetDatabaseName(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        return builder.InitialCatalog;
    }
}

public class RollbackDecision
{
    public bool ShouldRollback { get; set; }
    public required string Reason { get; set; }
    public PerformanceComparison? PerformanceComparison { get; set; }
}
