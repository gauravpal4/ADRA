namespace Agent.Backend.DTOs;

/// <summary>
/// Data Transfer Object for PendingAction (API responses).
/// </summary>
public class ProposalDto
{
    public int Id { get; set; }
    public required string TsqlCode { get; set; }
    public required string Reasoning { get; set; }
    public required string RollbackSql { get; set; }
    public required string RiskLevel { get; set; }
    public required string Status { get; set; }
    public string? EstimatedImpact { get; set; }
    public string? TargetQuery { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "DBAAgent";
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
}

/// <summary>
/// Request to approve a proposal.
/// </summary>
public class ApproveProposalRequest
{
    public required string ApproverName { get; set; }
    public string? Comments { get; set; }
}

/// <summary>
/// Request to reject a proposal.
/// </summary>
public class RejectProposalRequest
{
    public required string RejectorName { get; set; }
    public required string Reason { get; set; }
}

/// <summary>
/// Response after approval/rejection.
/// </summary>
public class ProposalActionResponse
{
    public int Id { get; set; }
    public required string Status { get; set; }
    public string? ActionBy { get; set; }
    public DateTime? ActionAt { get; set; }
    public required string Message { get; set; }
}

/// <summary>
/// List of proposals with pagination.
/// </summary>
public class ProposalListResponse
{
    public List<ProposalDto> Proposals { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}
