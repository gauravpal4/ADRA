namespace Agent.Backend.Models;

/// <summary>
/// Stores agent reasoning for observability (LangSmith-style tracing).
/// </summary>
public class AgentThought
{
    public long Id { get; set; }

    public int? ProposalId { get; set; } // Nullable - not all thoughts are tied to proposals
    public required string AgentName { get; set; } // DBA, Safety, Orchestrator
    public required string ThoughtType { get; set; } // observation, thought, action, validation
    public required string Content { get; set; }
    public string? Metadata { get; set; } // JSON string

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    // Navigation property
    public PendingAction? Proposal { get; set; }
}

/// <summary>
/// Agent name enumeration.
/// </summary>
public static class AgentName
{
    public const string DBA = "DBA";
    public const string Safety = "Safety";
    public const string Orchestrator = "Orchestrator";
}

/// <summary>
/// Thought type enumeration.
/// </summary>
public static class ThoughtType
{
    public const string Observation = "observation";
    public const string Thought = "thought";
    public const string Action = "action";
    public const string Validation = "validation";
}

/// <summary>
/// Strongly-typed agent thought for SignalR streaming.
/// </summary>
public class AgentThoughtDto
{
    public required string Id { get; set; }
    public DateTime Timestamp { get; set; }
    public required string AgentName { get; set; }
    public required string Type { get; set; }
    public required string Content { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
}
