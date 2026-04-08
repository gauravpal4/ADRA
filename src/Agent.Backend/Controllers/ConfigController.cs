using Agent.Backend.Configuration;
using Agent.Backend.Models;
using Agent.Backend.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Agent.Backend.Controllers;

/// <summary>
/// Controller for system configuration and diagnostics.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ConfigController : ControllerBase
{
    private readonly MonitoringOptions _monitoringOptions;
    private readonly RollbackOptions _rollbackOptions;
    private readonly SignalROptions _signalROptions;
    private readonly IAgentThoughtsRepository _thoughtsRepository;
    private readonly ILogger<ConfigController> _logger;

    public ConfigController(
        IOptions<MonitoringOptions> monitoringOptions,
        IOptions<RollbackOptions> rollbackOptions,
        IOptions<SignalROptions> signalROptions,
        IAgentThoughtsRepository thoughtsRepository,
        ILogger<ConfigController> logger)
    {
        _monitoringOptions = monitoringOptions.Value;
        _rollbackOptions = rollbackOptions.Value;
        _signalROptions = signalROptions.Value;
        _thoughtsRepository = thoughtsRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get current monitoring configuration.
    /// </summary>
    [HttpGet("monitoring")]
    [ProducesResponseType(typeof(MonitoringOptions), StatusCodes.Status200OK)]
    public IActionResult GetMonitoringConfig()
    {
        return Ok(new
        {
            enabled = _monitoringOptions.Enabled,
            intervalSeconds = _monitoringOptions.IntervalSeconds,
            topQueriesCount = _monitoringOptions.TopQueriesCount,
            sortBy = _monitoringOptions.SortBy,
            thresholds = new
            {
                minCpuTimeMs = _monitoringOptions.MinCpuTimeMs,
                minLogicalReads = _monitoringOptions.MinLogicalReads,
                minDurationMs = _monitoringOptions.MinDurationMs
            },
            autoGenerateProposals = _monitoringOptions.AutoGenerateProposals
        });
    }

    /// <summary>
    /// Get current rollback configuration.
    /// </summary>
    [HttpGet("rollback")]
    [ProducesResponseType(typeof(RollbackOptions), StatusCodes.Status200OK)]
    public IActionResult GetRollbackConfig()
    {
        return Ok(new
        {
            autoRollbackEnabled = _rollbackOptions.AutoRollbackEnabled,
            waitTimeMinutes = _rollbackOptions.WaitTimeMinutes,
            degradationThresholdPercent = _rollbackOptions.DegradationThresholdPercent,
            minExecutionCount = _rollbackOptions.MinExecutionCount,
            monitoredMetrics = _rollbackOptions.MonitoredMetrics,
            notifyOnRollback = _rollbackOptions.NotifyOnRollback
        });
    }

    /// <summary>
    /// Get SignalR configuration.
    /// </summary>
    [HttpGet("signalr")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetSignalRConfig()
    {
        return Ok(new
        {
            maxBufferSize = _signalROptions.MaxBufferSize,
            keepAliveInterval = _signalROptions.KeepAliveInterval.TotalSeconds,
            clientTimeout = _signalROptions.ClientTimeoutInterval.TotalSeconds,
            enableDetailedErrors = _signalROptions.EnableDetailedErrors
        });
    }

    /// <summary>
    /// Get recent agent thoughts (debugging/observability).
    /// </summary>
    [HttpGet("agent-thoughts")]
    [ProducesResponseType(typeof(IEnumerable<AgentThought>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRecentThoughts([FromQuery] int limit = 50)
    {
        try
        {
            var thoughts = await _thoughtsRepository.GetRecentAsync(limit);
            return Ok(thoughts);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving agent thoughts");
            return StatusCode(500, "Failed to retrieve agent thoughts");
        }
    }

    /// <summary>
    /// Get agent thoughts by agent name.
    /// </summary>
    [HttpGet("agent-thoughts/{agentName}")]
    [ProducesResponseType(typeof(IEnumerable<AgentThought>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetThoughtsByAgent(string agentName, [FromQuery] int limit = 50)
    {
        try
        {
            var thoughts = await _thoughtsRepository.GetByAgentNameAsync(agentName, limit);
            return Ok(thoughts);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving thoughts for agent {AgentName}", agentName);
            return StatusCode(500, "Failed to retrieve agent thoughts");
        }
    }

    /// <summary>
    /// Get system information and version.
    /// </summary>
    [HttpGet("info")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetSystemInfo()
    {
        return Ok(new
        {
            service = "ADRA - Autonomous Database Reliability Agent",
            version = "1.0.0",
            environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production",
            timestamp = DateTime.UtcNow,
            features = new
            {
                monitoring = _monitoringOptions.Enabled,
                autoProposals = _monitoringOptions.AutoGenerateProposals,
                autoRollback = _rollbackOptions.AutoRollbackEnabled
            }
        });
    }
}
