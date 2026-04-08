namespace Agent.Backend.Models;

/// <summary>
/// Immutable audit log for compliance (SOC 2, GDPR).
/// </summary>
public class AuditLog
{
    public long Id { get; set; }

    public required string EntityType { get; set; } // PendingAction, ExecutionLog, etc.
    public int EntityId { get; set; }
    public required string Action { get; set; } // Created, Approved, Executed, RolledBack

    public required string PerformedBy { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public string? OldValue { get; set; } // JSON snapshot
    public string? NewValue { get; set; } // JSON snapshot

    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}

/// <summary>
/// Entity type enumeration for audit logging.
/// </summary>
public static class AuditEntityType
{
    public const string PendingAction = "PendingAction";
    public const string ExecutionLog = "ExecutionLog";
    public const string PerformanceMetric = "PerformanceMetric";
    public const string AgentThought = "AgentThought";
}

/// <summary>
/// Audit action enumeration.
/// </summary>
public static class AuditAction
{
    public const string Created = "Created";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Executed = "Executed";
    public const string RolledBack = "RolledBack";
    public const string Updated = "Updated";
    public const string Deleted = "Deleted";
}
