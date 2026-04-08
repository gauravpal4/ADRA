namespace Agent.Backend.Configuration;

/// <summary>
/// Monitoring service configuration options.
/// </summary>
public class MonitoringOptions
{
    public const string SectionName = "Monitoring";

    /// <summary>
    /// Interval in seconds between monitoring checks.
    /// </summary>
    public int IntervalSeconds { get; set; } = 60;

    /// <summary>
    /// Number of top expensive queries to retrieve from DMVs.
    /// </summary>
    public int TopQueriesCount { get; set; } = 10;

    /// <summary>
    /// Sort expensive queries by: "cpu", "reads", or "duration".
    /// </summary>
    public string SortBy { get; set; } = "cpu";

    /// <summary>
    /// Minimum CPU time (ms) threshold to consider a query expensive.
    /// </summary>
    public long MinCpuTimeMs { get; set; } = 1000;

    /// <summary>
    /// Minimum logical reads threshold to consider a query expensive.
    /// </summary>
    public long MinLogicalReads { get; set; } = 10000;

    /// <summary>
    /// Minimum duration (ms) threshold to consider a query expensive.
    /// </summary>
    public long MinDurationMs { get; set; } = 500;

    /// <summary>
    /// Enable automatic proposal generation for detected slow queries.
    /// </summary>
    public bool AutoGenerateProposals { get; set; } = true;

    /// <summary>
    /// Enable monitoring (can be toggled at runtime).
    /// </summary>
    public bool Enabled { get; set; } = true;
}
