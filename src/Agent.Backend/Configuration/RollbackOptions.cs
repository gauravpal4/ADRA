namespace Agent.Backend.Configuration;

/// <summary>
/// Performance verification and rollback configuration options.
/// </summary>
public class RollbackOptions
{
    public const string SectionName = "Rollback";

    /// <summary>
    /// Wait time in minutes after executing a proposal before capturing post-execution metrics.
    /// </summary>
    public int WaitTimeMinutes { get; set; } = 5;

    /// <summary>
    /// Percentage threshold for performance degradation that triggers auto-rollback.
    /// If any metric worsens by more than this percentage, rollback is executed.
    /// </summary>
    public decimal DegradationThresholdPercent { get; set; } = 10.0m;

    /// <summary>
    /// Enable automatic rollback when performance degrades.
    /// </summary>
    public bool AutoRollbackEnabled { get; set; } = true;

    /// <summary>
    /// Minimum number of query executions required before/after to consider metrics valid.
    /// </summary>
    public int MinExecutionCount { get; set; } = 10;

    /// <summary>
    /// Metrics to monitor for rollback decision (CPU, Reads, Duration).
    /// </summary>
    public List<string> MonitoredMetrics { get; set; } = new() { "CPU", "Reads", "Duration" };

    /// <summary>
    /// Send notification when rollback is executed.
    /// </summary>
    public bool NotifyOnRollback { get; set; } = true;
}
