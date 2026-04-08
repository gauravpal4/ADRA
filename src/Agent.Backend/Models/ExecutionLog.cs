namespace Agent.Backend.Models;

/// <summary>
/// Audit trail of all TSQL executions (proposals and rollbacks).
/// </summary>
public class ExecutionLog
{
    public int Id { get; set; }

    public int ProposalId { get; set; }
    public required string Phase { get; set; } // proposal, rollback
    public required string TsqlExecuted { get; set; }

    // Execution timing
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public int? DurationMs { get; set; } // Computed from StartedAt - CompletedAt

    // Execution results
    public int? RowsAffected { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsSuccess { get; set; } = true;

    // Context
    public required string ExecutedBy { get; set; }
    public required string ServerName { get; set; }
    public required string DatabaseName { get; set; }

    // Navigation property
    public PendingAction? Proposal { get; set; }
}

/// <summary>
/// Execution phase enumeration.
/// </summary>
public static class ExecutionPhase
{
    public const string Proposal = "proposal";
    public const string Rollback = "rollback";
}
