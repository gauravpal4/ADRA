namespace Agent.Backend.Models;

/// <summary>
/// DMV query statistics from SQL Server.
/// </summary>
public class QueryStats
{
    public required string QueryId { get; set; }
    public required string QueryText { get; set; }

    // Performance metrics
    public long TotalCpuTimeMs { get; set; }
    public long TotalLogicalReads { get; set; }
    public long TotalPhysicalReads { get; set; }
    public long TotalDurationMs { get; set; }
    public int ExecutionCount { get; set; }

    // Averages
    public long AvgCpuTimeMs { get; set; }
    public long AvgLogicalReads { get; set; }
    public long AvgDurationMs { get; set; }

    // Query plan
    public string? ExecutionPlan { get; set; } // XML
    public byte[]? PlanHandle { get; set; }

    public DateTime LastExecuted { get; set; }
}

/// <summary>
/// Table schema information from SQL Server.
/// </summary>
public class TableSchema
{
    public required string TableName { get; set; }
    public required string SchemaName { get; set; }
    public List<ColumnInfo> Columns { get; set; } = new();
    public List<IndexInfo> Indexes { get; set; } = new();
    public long RowCount { get; set; }
    public decimal DataSizeMB { get; set; }
}

/// <summary>
/// Column information.
/// </summary>
public class ColumnInfo
{
    public required string Name { get; set; }
    public required string DataType { get; set; }
    public int? MaxLength { get; set; }
    public bool IsNullable { get; set; }
    public bool IsIdentity { get; set; }
    public bool IsPrimaryKey { get; set; }
}

/// <summary>
/// Index information.
/// </summary>
public class IndexInfo
{
    public required string Name { get; set; }
    public required string Type { get; set; } // CLUSTERED, NONCLUSTERED, etc.
    public required string Columns { get; set; } // Comma-separated
    public bool IsUnique { get; set; }
}

/// <summary>
/// Health status for monitoring.
/// </summary>
public class HealthStatus
{
    public bool IsHealthy { get; set; }
    public Dictionary<string, bool> Checks { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public DateTime CheckedAt { get; set; } = DateTime.UtcNow;
}
