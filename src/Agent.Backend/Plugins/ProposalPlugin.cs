using System.ComponentModel;
using Agent.Backend.Models;
using Agent.Backend.Repositories;
using Agent.Backend.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.SemanticKernel;

namespace Agent.Backend.Plugins;

/// <summary>
/// Semantic Kernel plugin for managing optimization proposals.
/// Provides functions for creating, retrieving, and managing proposals.
/// </summary>
public class ProposalPlugin
{
    private readonly IPendingActionsRepository _proposalRepository;
    private readonly IAgentThoughtsRepository _thoughtsRepository;
    private readonly IHubContext<ThoughtStreamHub> _hubContext;
    private readonly ILogger<ProposalPlugin> _logger;

    public ProposalPlugin(
        IPendingActionsRepository proposalRepository,
        IAgentThoughtsRepository thoughtsRepository,
        IHubContext<ThoughtStreamHub> hubContext,
        ILogger<ProposalPlugin> logger)
    {
        _proposalRepository = proposalRepository;
        _thoughtsRepository = thoughtsRepository;
        _hubContext = hubContext;
        _logger = logger;
    }

    [KernelFunction("create_proposal")]
    [Description("Creates a new optimization proposal with TSQL code, reasoning, rollback SQL, and risk assessment")]
    public async Task<string> CreateProposalAsync(
        [Description("The T-SQL code to execute (e.g., CREATE INDEX ...)")] string tsqlCode,
        [Description("Detailed reasoning explaining why this optimization is needed")] string reasoning,
        [Description("The T-SQL code to rollback the change (e.g., DROP INDEX ...)")] string rollbackSql,
        [Description("Risk level: LOW, MEDIUM, or HIGH")] string riskLevel,
        [Description("The target query that will benefit from this change")] string? targetQuery = null,
        [Description("Estimated performance impact (e.g., '850ms ? 10ms (98.8% faster)')")] string? estimatedImpact = null)
    {
        try
        {
            _logger.LogInformation("Creating new proposal with risk level {RiskLevel}", riskLevel);

            // Validate risk level
            var validRiskLevels = new[] { "LOW", "MEDIUM", "HIGH" };
            if (!validRiskLevels.Contains(riskLevel.ToUpper()))
            {
                return $"Error: Invalid risk level '{riskLevel}'. Must be LOW, MEDIUM, or HIGH.";
            }

            var proposal = new PendingAction
            {
                TsqlCode = tsqlCode,
                Reasoning = reasoning,
                RollbackSql = rollbackSql,
                RiskLevel = riskLevel.ToUpper(),
                Status = "pending",
                TargetQuery = targetQuery,
                EstimatedImpact = estimatedImpact,
                CreatedBy = "DBAAgent"
            };

            var proposalId = await _proposalRepository.CreateAsync(proposal);

            _logger.LogInformation("Created proposal {ProposalId}", proposalId);

            return $"? Proposal #{proposalId} created successfully!\n" +
                   $"Status: PENDING\n" +
                   $"Risk Level: {riskLevel}\n" +
                   $"Awaiting human approval before execution.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating proposal");
            return $"Error: {ex.Message}";
        }
    }

    [KernelFunction("get_pending_proposals")]
    [Description("Gets all proposals that are pending human approval")]
    public async Task<string> GetPendingProposalsAsync()
    {
        try
        {
            _logger.LogInformation("Getting pending proposals");

            var proposals = await _proposalRepository.GetPendingAsync();
            var proposalList = proposals.ToList();

            if (!proposalList.Any())
            {
                return "No pending proposals found.";
            }

            var results = new System.Text.StringBuilder();
            results.AppendLine($"Found {proposalList.Count} pending proposal(s):\n");

            foreach (var proposal in proposalList)
            {
                results.AppendLine($"Proposal #{proposal.Id}");
                results.AppendLine($"Created: {proposal.CreatedAt:yyyy-MM-dd HH:mm:ss} by {proposal.CreatedBy}");
                results.AppendLine($"Risk Level: {proposal.RiskLevel}");
                results.AppendLine($"TSQL: {proposal.TsqlCode.Substring(0, Math.Min(100, proposal.TsqlCode.Length))}...");
                results.AppendLine($"Reasoning: {proposal.Reasoning.Substring(0, Math.Min(150, proposal.Reasoning.Length))}...");
                if (!string.IsNullOrEmpty(proposal.EstimatedImpact))
                {
                    results.AppendLine($"Estimated Impact: {proposal.EstimatedImpact}");
                }
                results.AppendLine();
            }

            return results.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting pending proposals");
            return $"Error: {ex.Message}";
        }
    }

    [KernelFunction("get_proposal_by_id")]
    [Description("Gets detailed information about a specific proposal by its ID")]
    public async Task<string> GetProposalByIdAsync(
        [Description("The proposal ID to retrieve")] int proposalId)
    {
        try
        {
            _logger.LogInformation("Getting proposal {ProposalId}", proposalId);

            var proposal = await _proposalRepository.GetByIdAsync(proposalId);

            if (proposal == null)
            {
                return $"Proposal #{proposalId} not found.";
            }

            var results = new System.Text.StringBuilder();
            results.AppendLine($"Proposal #{proposal.Id}");
            results.AppendLine($"Status: {proposal.Status}");
            results.AppendLine($"Risk Level: {proposal.RiskLevel}");
            results.AppendLine($"Created: {proposal.CreatedAt:yyyy-MM-dd HH:mm:ss} by {proposal.CreatedBy}");
            results.AppendLine();
            results.AppendLine("TSQL Code:");
            results.AppendLine(proposal.TsqlCode);
            results.AppendLine();
            results.AppendLine("Reasoning:");
            results.AppendLine(proposal.Reasoning);
            results.AppendLine();
            results.AppendLine("Rollback SQL:");
            results.AppendLine(proposal.RollbackSql);
            results.AppendLine();

            if (!string.IsNullOrEmpty(proposal.TargetQuery))
            {
                results.AppendLine("Target Query:");
                results.AppendLine(proposal.TargetQuery);
                results.AppendLine();
            }

            if (!string.IsNullOrEmpty(proposal.EstimatedImpact))
            {
                results.AppendLine($"Estimated Impact: {proposal.EstimatedImpact}");
                results.AppendLine();
            }

            if (proposal.Status == ProposalStatus.Approved && proposal.ApprovedBy != null)
            {
                results.AppendLine($"Approved by: {proposal.ApprovedBy}");
                results.AppendLine($"Approved at: {proposal.ApprovedAt:yyyy-MM-dd HH:mm:ss}");
                if (!string.IsNullOrEmpty(proposal.ApprovalComments))
                {
                    results.AppendLine($"Comments: {proposal.ApprovalComments}");
                }
            }

            if (proposal.Status == ProposalStatus.Rejected && proposal.RejectedBy != null)
            {
                results.AppendLine($"Rejected by: {proposal.RejectedBy}");
                results.AppendLine($"Rejected at: {proposal.RejectedAt:yyyy-MM-dd HH:mm:ss}");
                results.AppendLine($"Reason: {proposal.RejectionReason}");
            }

            return results.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting proposal {ProposalId}", proposalId);
            return $"Error: {ex.Message}";
        }
    }

    [KernelFunction("record_thought")]
    [Description("Records an agent's thought, observation, or action for observability and debugging")]
    public async Task<string> RecordThoughtAsync(
        [Description("The agent name: DBA, Safety, or Orchestrator")] string agentName,
        [Description("Type of thought: observation, thought, action, or validation")] string thoughtType,
        [Description("The thought content (what the agent is thinking or doing)")] string content,
        [Description("Optional proposal ID this thought relates to")] int? proposalId = null)
    {
        try
        {
            // Validate agent name
            var validAgents = new[] { "DBA", "Safety", "Orchestrator" };
            if (!validAgents.Contains(agentName, StringComparer.OrdinalIgnoreCase))
            {
                return $"Error: Invalid agent name '{agentName}'. Must be DBA, Safety, or Orchestrator.";
            }

            // Validate thought type
            var validTypes = new[] { "observation", "thought", "action", "validation" };
            if (!validTypes.Contains(thoughtType, StringComparer.OrdinalIgnoreCase))
            {
                return $"Error: Invalid thought type '{thoughtType}'. Must be observation, thought, action, or validation.";
            }

            var thought = new AgentThought
            {
                ProposalId = proposalId,
                AgentName = agentName,
                ThoughtType = thoughtType,
                Content = content
            };

            var thoughtId = await _thoughtsRepository.CreateAsync(thought);

            // Broadcast to SignalR clients
            await _hubContext.BroadcastThoughtAsync(thought);

            _logger.LogInformation(
                "Recorded {ThoughtType} from {AgentName}: {Content}",
                thoughtType,
                agentName,
                content.Substring(0, Math.Min(50, content.Length)));

            return $"Thought #{thoughtId} recorded successfully.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording thought");
            return $"Error: {ex.Message}";
        }
    }

    [KernelFunction("get_proposal_thoughts")]
    [Description("Gets all agent thoughts related to a specific proposal for understanding the decision-making process")]
    public async Task<string> GetProposalThoughtsAsync(
        [Description("The proposal ID")] int proposalId)
    {
        try
        {
            _logger.LogInformation("Getting thoughts for proposal {ProposalId}", proposalId);

            var thoughts = await _thoughtsRepository.GetByProposalIdAsync(proposalId);
            var thoughtList = thoughts.ToList();

            if (!thoughtList.Any())
            {
                return $"No thoughts found for proposal #{proposalId}.";
            }

            var results = new System.Text.StringBuilder();
            results.AppendLine($"Agent Thoughts for Proposal #{proposalId}:\n");

            foreach (var thought in thoughtList)
            {
                var emoji = thought.ThoughtType switch
                {
                    ThoughtType.Observation => "??",
                    ThoughtType.Thought => "??",
                    ThoughtType.Action => "??",
                    ThoughtType.Validation => "?",
                    _ => "??"
                };

                results.AppendLine($"{emoji} [{thought.Timestamp:HH:mm:ss}] {thought.AgentName}/{thought.ThoughtType}:");
                results.AppendLine($"   {thought.Content}");
                results.AppendLine();
            }

            return results.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting thoughts for proposal {ProposalId}", proposalId);
            return $"Error: {ex.Message}";
        }
    }

    [KernelFunction("get_proposal_count")]
    [Description("Gets the count of proposals by status")]
    public async Task<string> GetProposalCountAsync(
        [Description("Optional status filter: pending, approved, rejected, executed, or rolled_back")] string? status = null)
    {
        try
        {
            _logger.LogInformation("Getting proposal count for status {Status}", status ?? "all");

            var count = await _proposalRepository.GetCountAsync(status);

            return status == null
                ? $"Total proposals: {count}"
                : $"Proposals with status '{status}': {count}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting proposal count");
            return $"Error: {ex.Message}";
        }
    }
}
