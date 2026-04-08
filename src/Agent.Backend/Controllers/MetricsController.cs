using Agent.Backend.DTOs;
using Agent.Backend.Models;
using Agent.Backend.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace Agent.Backend.Controllers;

/// <summary>
/// Controller for performance metrics and comparisons.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class MetricsController : ControllerBase
{
    private readonly IPerformanceMetricsRepository _metricsRepository;
    private readonly IDatabaseMonitorRepository _monitorRepository;
    private readonly ILogger<MetricsController> _logger;

    public MetricsController(
        IPerformanceMetricsRepository metricsRepository,
        IDatabaseMonitorRepository monitorRepository,
        ILogger<MetricsController> logger)
    {
        _metricsRepository = metricsRepository;
        _monitorRepository = monitorRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get performance metrics for a specific proposal.
    /// </summary>
    [HttpGet("proposal/{proposalId}")]
    [ProducesResponseType(typeof(IEnumerable<PerformanceMetric>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMetricsByProposal(int proposalId)
    {
        try
        {
            var metrics = await _metricsRepository.GetByProposalIdAsync(proposalId);
            return Ok(metrics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving metrics for proposal {ProposalId}", proposalId);
            return StatusCode(500, new ErrorResponse
            {
                Error = new ErrorDetail
                {
                    Code = ErrorCodes.DatabaseError,
                    Message = "Failed to retrieve metrics",
                    Path = Request.Path
                }
            });
        }
    }

    /// <summary>
    /// Get performance comparison (before/after) for a proposal.
    /// </summary>
    [HttpGet("proposal/{proposalId}/comparison")]
    [ProducesResponseType(typeof(MetricsComparisonDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetComparison(int proposalId)
    {
        try
        {
            var comparison = await _metricsRepository.GetComparisonAsync(proposalId);

            if (comparison == null)
            {
                return NotFound(new ErrorResponse
                {
                    Error = new ErrorDetail
                    {
                        Code = ErrorCodes.ProposalNotFound,
                        Message = $"No metrics found for proposal {proposalId}",
                        Path = Request.Path
                    }
                });
            }

            var baseline = await _metricsRepository.GetBaselineAsync(proposalId);
            var current = await _metricsRepository.GetCurrentAsync(proposalId);

            var response = new MetricsComparisonDto
            {
                ProposalId = proposalId,
                Baseline = baseline != null ? new BaselineMetrics
                {
                    CpuTimeMs = baseline.CpuTimeMs,
                    LogicalReads = baseline.LogicalReads,
                    DurationMs = baseline.DurationMs,
                    CapturedAt = baseline.CapturedAt
                } : null,
                Current = current != null ? new CurrentMetrics
                {
                    CpuTimeMs = current.CpuTimeMs,
                    LogicalReads = current.LogicalReads,
                    DurationMs = current.DurationMs,
                    CapturedAt = current.CapturedAt
                } : null,
                Improvement = new ImprovementMetrics
                {
                    CpuTimeReduction = $"{comparison.CpuReductionPct:F1}%",
                    LogicalReadsReduction = $"{comparison.ReadsReductionPct:F1}%",
                    DurationReduction = $"{comparison.DurationReductionPct:F1}%"
                },
                Status = comparison.PerformanceStatus.ToLower()
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving comparison for proposal {ProposalId}", proposalId);
            return StatusCode(500, new ErrorResponse
            {
                Error = new ErrorDetail
                {
                    Code = ErrorCodes.DatabaseError,
                    Message = "Failed to retrieve metrics comparison",
                    Path = Request.Path
                }
            });
        }
    }

    /// <summary>
    /// Get top expensive queries from the production database.
    /// </summary>
    [HttpGet("expensive-queries")]
    [ProducesResponseType(typeof(QueryMetricsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetExpensiveQueries(
        [FromQuery] string sortBy = "cpu",
        [FromQuery] int topN = 10)
    {
        try
        {
            var queries = await _monitorRepository.GetTopExpensiveQueriesAsync(sortBy, topN);

            var response = new QueryMetricsResponse
            {
                Queries = queries.Select(q => new QueryMetricDto
                {
                    QueryId = q.QueryId,
                    QueryText = q.QueryText.Length > 500 
                        ? q.QueryText.Substring(0, 500) + "..." 
                        : q.QueryText,
                    CpuTimeMs = q.TotalCpuTimeMs,
                    LogicalReads = q.TotalLogicalReads,
                    DurationMs = q.TotalDurationMs,
                    ExecutionCount = q.ExecutionCount,
                    LastExecuted = q.LastExecuted
                }).ToList(),
                Total = queries.Count()
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expensive queries");
            return StatusCode(500, new ErrorResponse
            {
                Error = new ErrorDetail
                {
                    Code = ErrorCodes.DatabaseError,
                    Message = "Failed to retrieve expensive queries",
                    Path = Request.Path
                }
            });
        }
    }

    /// <summary>
    /// Get table schema information.
    /// </summary>
    [HttpGet("schema/{tableName}")]
    [ProducesResponseType(typeof(TableSchema), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTableSchema(string tableName)
    {
        try
        {
            var schema = await _monitorRepository.GetTableSchemaAsync(tableName);

            if (schema == null)
            {
                return NotFound(new ErrorResponse
                {
                    Error = new ErrorDetail
                    {
                        Code = ErrorCodes.ProposalNotFound,
                        Message = $"Table '{tableName}' not found",
                        Path = Request.Path
                    }
                });
            }

            return Ok(schema);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving schema for table {TableName}", tableName);
            return StatusCode(500, new ErrorResponse
            {
                Error = new ErrorDetail
                {
                    Code = ErrorCodes.DatabaseError,
                    Message = "Failed to retrieve table schema",
                    Path = Request.Path
                }
            });
        }
    }

    /// <summary>
    /// Get database health status.
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(typeof(HealthStatus), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDatabaseHealth()
    {
        try
        {
            var health = await _monitorRepository.GetHealthStatusAsync();
            return Ok(health);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking database health");
            return StatusCode(500, new ErrorResponse
            {
                Error = new ErrorDetail
                {
                    Code = ErrorCodes.DatabaseError,
                    Message = "Failed to check database health",
                    Path = Request.Path
                }
            });
        }
    }
}
