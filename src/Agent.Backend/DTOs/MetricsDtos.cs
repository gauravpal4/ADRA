namespace Agent.Backend.DTOs;

/// <summary>
/// Performance metrics comparison DTO.
/// </summary>
public class MetricsComparisonDto
{
    public int ProposalId { get; set; }
    public BaselineMetrics? Baseline { get; set; }
    public CurrentMetrics? Current { get; set; }
    public ImprovementMetrics? Improvement { get; set; }
    public required string Status { get; set; } // improved, degraded, no_change
}

/// <summary>
/// Baseline metrics before optimization.
/// </summary>
public class BaselineMetrics
{
    public long CpuTimeMs { get; set; }
    public long LogicalReads { get; set; }
    public long DurationMs { get; set; }
    public DateTime CapturedAt { get; set; }
}

/// <summary>
/// Current metrics after optimization.
/// </summary>
public class CurrentMetrics
{
    public long CpuTimeMs { get; set; }
    public long LogicalReads { get; set; }
    public long DurationMs { get; set; }
    public DateTime CapturedAt { get; set; }
}

/// <summary>
/// Improvement percentages.
/// </summary>
public class ImprovementMetrics
{
    public string CpuTimeReduction { get; set; } = "0%";
    public string LogicalReadsReduction { get; set; } = "0%";
    public string DurationReduction { get; set; } = "0%";
}

/// <summary>
/// Query metrics list response.
/// </summary>
public class QueryMetricsResponse
{
    public List<QueryMetricDto> Queries { get; set; } = new();
    public int Total { get; set; }
}

/// <summary>
/// Single query metric.
/// </summary>
public class QueryMetricDto
{
    public required string QueryId { get; set; }
    public required string QueryText { get; set; }
    public long CpuTimeMs { get; set; }
    public long LogicalReads { get; set; }
    public long DurationMs { get; set; }
    public int ExecutionCount { get; set; }
    public DateTime LastExecuted { get; set; }
}
