namespace Agent.Backend.Models;

/// <summary>
/// Before/after performance metrics for proposals.
/// </summary>
public class PerformanceMetric
{
    public int Id { get; set; }

    public int ProposalId { get; set; }
    public required string Phase { get; set; } // baseline, current

    // Query identification
    public required string QueryId { get; set; }
    public string? QueryText { get; set; }

    // Performance metrics
    public long CpuTimeMs { get; set; }
    public long LogicalReads { get; set; }
    public long PhysicalReads { get; set; }
    public long DurationMs { get; set; }
    public int ExecutionCount { get; set; }

    // Query plan
    public byte[]? PlanHandle { get; set; }
    public string? QueryPlan { get; set; } // XML as string

    public DateTime CapturedAt { get; set; } = DateTime.UtcNow;

    // Navigation property
    public PendingAction? Proposal { get; set; }
}

/// <summary>
/// Metric phase enumeration.
/// </summary>
public static class MetricPhase
{
    public const string Baseline = "baseline";
    public const string Current = "current";
}

/// <summary>
/// Performance comparison result.
/// </summary>
public class PerformanceComparison
{
    public int ProposalId { get; set; }

    // Baseline metrics
    public long BaselineCpuMs { get; set; }
    public long BaselineReads { get; set; }
    public long BaselineDurationMs { get; set; }

    // Current metrics
    public long CurrentCpuMs { get; set; }
    public long CurrentReads { get; set; }
    public long CurrentDurationMs { get; set; }

    // Improvement percentages
    public decimal CpuReductionPct { get; set; }
    public decimal ReadsReductionPct { get; set; }
    public decimal DurationReductionPct { get; set; }

    public required string PerformanceStatus { get; set; } // Improved, Degraded, NoChange
}

/// <summary>
/// Performance status enumeration.
/// </summary>
public static class PerformanceStatus
{
    public const string Improved = "Improved";
    public const string Degraded = "Degraded";
    public const string NoChange = "NoChange";
}
