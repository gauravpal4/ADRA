using Agent.Backend.Configuration;
using Agent.Backend.Models;
using Agent.Backend.Repositories;
using Microsoft.Extensions.Options;

namespace Agent.Backend.Services;

/// <summary>
/// Background service that continuously monitors the production database for slow queries.
/// Runs on a configurable interval and can trigger AI-based optimization proposals.
/// </summary>
public class MonitoringBackgroundService : BackgroundService
{
    private readonly IDatabaseMonitorRepository _monitorRepository;
    private readonly IPendingActionsRepository _proposalRepository;
    private readonly IAgentThoughtsRepository _thoughtsRepository;
    private readonly MonitoringOptions _monitoringOptions;
    private readonly ILogger<MonitoringBackgroundService> _logger;
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public MonitoringBackgroundService(
        IServiceScopeFactory serviceScopeFactory,
        IOptions<MonitoringOptions> monitoringOptions,
        ILogger<MonitoringBackgroundService> logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _monitoringOptions = monitoringOptions.Value;
        _logger = logger;

        // Note: We use IServiceScopeFactory because BackgroundService is a singleton
        // but repositories are scoped. We create a scope for each monitoring cycle.
        using var scope = serviceScopeFactory.CreateScope();
        _monitorRepository = scope.ServiceProvider.GetRequiredService<IDatabaseMonitorRepository>();
        _proposalRepository = scope.ServiceProvider.GetRequiredService<IPendingActionsRepository>();
        _thoughtsRepository = scope.ServiceProvider.GetRequiredService<IAgentThoughtsRepository>();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Monitoring Background Service starting...");

        // Wait a bit before starting to allow the application to fully initialize
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!_monitoringOptions.Enabled)
                {
                    _logger.LogDebug("Monitoring is disabled, skipping this cycle");
                    await Task.Delay(TimeSpan.FromSeconds(_monitoringOptions.IntervalSeconds), stoppingToken);
                    continue;
                }

                await PerformMonitoringCycleAsync(stoppingToken);

                // Wait for the configured interval
                _logger.LogDebug(
                    "Monitoring cycle complete. Waiting {IntervalSeconds} seconds until next cycle",
                    _monitoringOptions.IntervalSeconds);

                await Task.Delay(TimeSpan.FromSeconds(_monitoringOptions.IntervalSeconds), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Monitoring Background Service is stopping due to cancellation");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in monitoring cycle");
                // Wait a bit before retrying to avoid tight error loops
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }

        _logger.LogInformation("Monitoring Background Service stopped");
    }

    private async Task PerformMonitoringCycleAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var monitorRepo = scope.ServiceProvider.GetRequiredService<IDatabaseMonitorRepository>();
        var thoughtsRepo = scope.ServiceProvider.GetRequiredService<IAgentThoughtsRepository>();

        _logger.LogInformation("Starting monitoring cycle...");

        // Check database health first
        var health = await monitorRepo.GetHealthStatusAsync();

        if (!health.IsHealthy)
        {
            _logger.LogWarning("Database health check failed: {Errors}", string.Join(", ", health.Errors));
            return;
        }

        // Get top expensive queries
        var expensiveQueries = await monitorRepo.GetTopExpensiveQueriesAsync(
            _monitoringOptions.SortBy,
            _monitoringOptions.TopQueriesCount);

        var queryList = expensiveQueries.ToList();

        if (!queryList.Any())
        {
            _logger.LogInformation("No expensive queries found in this cycle");
            return;
        }

        _logger.LogInformation("Found {Count} expensive queries", queryList.Count);

        // Log agent thought about findings
        await thoughtsRepo.CreateAsync(new AgentThought
        {
            AgentName = AgentName.DBA,
            ThoughtType = ThoughtType.Observation,
            Content = $"?? Monitoring cycle detected {queryList.Count} expensive queries"
        });

        // Analyze each query
        foreach (var query in queryList)
        {
            try
            {
                await AnalyzeQueryAsync(query, scope, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error analyzing query {QueryId}", query.QueryId);
            }
        }
    }

    private async Task AnalyzeQueryAsync(
        QueryStats query,
        IServiceScope scope,
        CancellationToken cancellationToken)
    {
        var thoughtsRepo = scope.ServiceProvider.GetRequiredService<IAgentThoughtsRepository>();

        // Check if query meets thresholds
        var meetsThreshold = query.TotalCpuTimeMs >= _monitoringOptions.MinCpuTimeMs ||
                            query.TotalLogicalReads >= _monitoringOptions.MinLogicalReads ||
                            query.TotalDurationMs >= _monitoringOptions.MinDurationMs;

        if (!meetsThreshold)
        {
            _logger.LogDebug("Query {QueryId} does not meet thresholds, skipping", query.QueryId);
            return;
        }

        _logger.LogInformation(
            "Analyzing expensive query {QueryId}: CPU={CpuMs}ms, Reads={Reads}, Duration={DurationMs}ms, Executions={Count}",
            query.QueryId,
            query.TotalCpuTimeMs,
            query.TotalLogicalReads,
            query.TotalDurationMs,
            query.ExecutionCount);

        // Log observation
        await thoughtsRepo.CreateAsync(new AgentThought
        {
            AgentName = AgentName.DBA,
            ThoughtType = ThoughtType.Observation,
            Content = $"?? Expensive query detected: {query.QueryText.Substring(0, Math.Min(100, query.QueryText.Length))}... " +
                     $"(CPU: {query.AvgCpuTimeMs}ms avg, {query.ExecutionCount} executions)"
        });

        // TODO: In Phase 4, this will invoke Semantic Kernel agents to analyze the query
        // and generate optimization proposals
        if (_monitoringOptions.AutoGenerateProposals)
        {
            _logger.LogInformation(
                "Auto-proposal generation enabled but AI agents not yet implemented for query {QueryId}",
                query.QueryId);

            await thoughtsRepo.CreateAsync(new AgentThought
            {
                AgentName = AgentName.DBA,
                ThoughtType = ThoughtType.Thought,
                Content = "?? This query needs optimization. Waiting for AI agent implementation to generate proposals."
            });

            // Placeholder for future AI integration:
            // var proposal = await _dbaAgent.AnalyzeAndProposeAsync(query, cancellationToken);
            // if (proposal != null)
            // {
            //     await _proposalRepository.CreateAsync(proposal);
            // }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Monitoring Background Service is stopping...");
        await base.StopAsync(cancellationToken);
    }
}
