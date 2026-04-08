namespace Agent.Backend.Models;

/// <summary>
/// Represents an AI-generated optimization proposal awaiting human approval.
/// </summary>
public class PendingAction
{
    public int Id { get; set; }

    public required string TsqlCode { get; set; }
    public required string Reasoning { get; set; }
    public required string RollbackSql { get; set; }
    public required string RiskLevel { get; set; } // LOW, MEDIUM, HIGH
    public string Status { get; set; } = "pending"; // pending, approved, rejected, executed, rolled_back

    public string? TargetQuery { get; set; }
    public string? ExecutionPlan { get; set; } // XML as string
    public string? EstimatedImpact { get; set; }

    // Creation tracking
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "DBAAgent";

    // Approval tracking
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ApprovalComments { get; set; }

    // Rejection tracking
    public string? RejectedBy { get; set; }
    public DateTime? RejectedAt { get; set; }
    public string? RejectionReason { get; set; }

    // Execution tracking
    public DateTime? ExecutedAt { get; set; }
    public int? ExecutionDurationMs { get; set; }

    // Rollback tracking
    public DateTime? RolledBackAt { get; set; }
    public string? RollbackReason { get; set; }
}

/// <summary>
/// Risk level enumeration for proposals.
/// </summary>
public static class RiskLevel
{
    public const string Low = "LOW";
    public const string Medium = "MEDIUM";
    public const string High = "HIGH";
}

/// <summary>
/// Status enumeration for proposals.
/// </summary>
public static class ProposalStatus
{
    public const string Pending = "pending";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
    public const string Executed = "executed";
    public const string RolledBack = "rolled_back";
}
