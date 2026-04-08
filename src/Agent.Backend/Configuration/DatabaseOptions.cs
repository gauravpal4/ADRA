namespace Agent.Backend.Configuration;

/// <summary>
/// Database connection configuration options.
/// </summary>
public class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";

    /// <summary>
    /// Connection string for the production database being monitored.
    /// </summary>
    public required string Production { get; set; }

    /// <summary>
    /// Connection string for the ADRA metadata database (proposals, logs, metrics).
    /// </summary>
    public required string Metadata { get; set; }

    /// <summary>
    /// Command timeout in seconds for database operations.
    /// </summary>
    public int CommandTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Connection timeout in seconds.
    /// </summary>
    public int ConnectionTimeoutSeconds { get; set; } = 15;

    /// <summary>
    /// Enable retry logic for transient failures.
    /// </summary>
    public bool EnableRetry { get; set; } = true;

    /// <summary>
    /// Maximum number of retry attempts.
    /// </summary>
    public int MaxRetryAttempts { get; set; } = 3;
}
