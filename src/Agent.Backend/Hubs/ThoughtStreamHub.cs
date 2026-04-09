using Agent.Backend.Models;
using Agent.Backend.Repositories;
using Microsoft.AspNetCore.SignalR;

namespace Agent.Backend.Hubs;

/// <summary>
/// SignalR Hub for streaming agent thoughts and events in real-time.
/// Clients can subscribe to receive live updates as agents analyze and optimize the database.
/// </summary>
public class ThoughtStreamHub : Hub
{
    private readonly IAgentThoughtsRepository _thoughtsRepository;
    private readonly ILogger<ThoughtStreamHub> _logger;

    public ThoughtStreamHub(
        IAgentThoughtsRepository thoughtsRepository,
        ILogger<ThoughtStreamHub> logger)
    {
        _thoughtsRepository = thoughtsRepository;
        _logger = logger;
    }

    /// <summary>
    /// Called when a client connects to the hub.
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);

        // Send welcome message
        await Clients.Caller.SendAsync("Connected", new
        {
            connectionId = Context.ConnectionId,
            message = "Connected to ADRA Thought Stream",
            timestamp = DateTime.UtcNow
        });

        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Called when a client disconnects from the hub.
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation(
            "Client disconnected: {ConnectionId}, Exception: {Exception}",
            Context.ConnectionId,
            exception?.Message);

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Subscribe to all agent thoughts (global stream).
    /// </summary>
    public async Task SubscribeToAllThoughts()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "AllThoughts");
        _logger.LogInformation("Client {ConnectionId} subscribed to all thoughts", Context.ConnectionId);

        await Clients.Caller.SendAsync("Subscribed", new
        {
            stream = "AllThoughts",
            message = "Subscribed to all agent thoughts",
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Subscribe to thoughts for a specific proposal.
    /// </summary>
    public async Task SubscribeToProposal(int proposalId)
    {
        var groupName = $"Proposal_{proposalId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} subscribed to proposal {ProposalId}",
            Context.ConnectionId,
            proposalId);

        await Clients.Caller.SendAsync("Subscribed", new
        {
            stream = groupName,
            proposalId,
            message = $"Subscribed to proposal #{proposalId}",
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Subscribe to thoughts from a specific agent.
    /// </summary>
    public async Task SubscribeToAgent(string agentName)
    {
        var groupName = $"Agent_{agentName}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} subscribed to agent {AgentName}",
            Context.ConnectionId,
            agentName);

        await Clients.Caller.SendAsync("Subscribed", new
        {
            stream = groupName,
            agentName,
            message = $"Subscribed to {agentName} agent",
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Unsubscribe from all thoughts.
    /// </summary>
    public async Task UnsubscribeFromAllThoughts()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "AllThoughts");
        _logger.LogInformation("Client {ConnectionId} unsubscribed from all thoughts", Context.ConnectionId);

        await Clients.Caller.SendAsync("Unsubscribed", new
        {
            stream = "AllThoughts",
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Unsubscribe from a specific proposal.
    /// </summary>
    public async Task UnsubscribeFromProposal(int proposalId)
    {
        var groupName = $"Proposal_{proposalId}";
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} unsubscribed from proposal {ProposalId}",
            Context.ConnectionId,
            proposalId);

        await Clients.Caller.SendAsync("Unsubscribed", new
        {
            stream = groupName,
            proposalId,
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Get recent thoughts (for initial load).
    /// </summary>
    public async Task GetRecentThoughts(int count = 20)
    {
        try
        {
            var thoughts = await _thoughtsRepository.GetRecentAsync(count);
            var thoughtList = thoughts.ToList();

            await Clients.Caller.SendAsync("RecentThoughts", new
            {
                thoughts = thoughtList.Select(t => new
                {
                    id = t.Id,
                    proposalId = t.ProposalId,
                    agentName = t.AgentName,
                    thoughtType = t.ThoughtType,
                    content = t.Content,
                    metadata = t.Metadata,
                    timestamp = t.Timestamp
                }),
                count = thoughtList.Count,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting recent thoughts");
            await Clients.Caller.SendAsync("Error", new
            {
                message = "Failed to get recent thoughts",
                error = ex.Message
            });
        }
    }

    /// <summary>
    /// Get thoughts for a specific proposal (for initial load).
    /// </summary>
    public async Task GetProposalThoughts(int proposalId)
    {
        try
        {
            var thoughts = await _thoughtsRepository.GetByProposalIdAsync(proposalId);
            var thoughtList = thoughts.ToList();

            await Clients.Caller.SendAsync("ProposalThoughts", new
            {
                proposalId,
                thoughts = thoughtList.Select(t => new
                {
                    id = t.Id,
                    agentName = t.AgentName,
                    thoughtType = t.ThoughtType,
                    content = t.Content,
                    metadata = t.Metadata,
                    timestamp = t.Timestamp
                }),
                count = thoughtList.Count,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting proposal thoughts for {ProposalId}", proposalId);
            await Clients.Caller.SendAsync("Error", new
            {
                message = $"Failed to get thoughts for proposal #{proposalId}",
                error = ex.Message
            });
        }
    }
}

/// <summary>
/// Extension class for broadcasting thoughts from services/agents.
/// </summary>
public static class ThoughtStreamExtensions
{
    /// <summary>
    /// Broadcasts an agent thought to all subscribed clients.
    /// Call this from agents after recording a thought.
    /// </summary>
    public static async Task BroadcastThoughtAsync(
        this IHubContext<ThoughtStreamHub> hubContext,
        AgentThought thought)
    {
        // Broadcast to all thoughts group
        await hubContext.Clients.Group("AllThoughts").SendAsync("NewThought", new
        {
            id = thought.Id,
            proposalId = thought.ProposalId,
            agentName = thought.AgentName,
            thoughtType = thought.ThoughtType,
            content = thought.Content,
            metadata = thought.Metadata,
            timestamp = thought.Timestamp
        });

        // Broadcast to specific proposal group if applicable
        if (thought.ProposalId.HasValue)
        {
            await hubContext.Clients.Group($"Proposal_{thought.ProposalId}")
                .SendAsync("NewThought", new
                {
                    id = thought.Id,
                    proposalId = thought.ProposalId,
                    agentName = thought.AgentName,
                    thoughtType = thought.ThoughtType,
                    content = thought.Content,
                    metadata = thought.Metadata,
                    timestamp = thought.Timestamp
                });
        }

        // Broadcast to specific agent group
        await hubContext.Clients.Group($"Agent_{thought.AgentName}")
            .SendAsync("NewThought", new
            {
                id = thought.Id,
                proposalId = thought.ProposalId,
                agentName = thought.AgentName,
                thoughtType = thought.ThoughtType,
                content = thought.Content,
                metadata = thought.Metadata,
                timestamp = thought.Timestamp
            });
    }

    /// <summary>
    /// Broadcasts a workflow event (e.g., "Analysis Started", "Proposal Created").
    /// </summary>
    public static async Task BroadcastEventAsync(
        this IHubContext<ThoughtStreamHub> hubContext,
        string eventType,
        object data)
    {
        await hubContext.Clients.Group("AllThoughts").SendAsync("WorkflowEvent", new
        {
            eventType,
            data,
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Broadcasts a proposal status change.
    /// </summary>
    public static async Task BroadcastProposalStatusAsync(
        this IHubContext<ThoughtStreamHub> hubContext,
        int proposalId,
        string oldStatus,
        string newStatus,
        string? changedBy = null)
    {
        var statusChange = new
        {
            proposalId,
            oldStatus,
            newStatus,
            changedBy,
            timestamp = DateTime.UtcNow
        };

        // Broadcast to all
        await hubContext.Clients.Group("AllThoughts")
            .SendAsync("ProposalStatusChanged", statusChange);

        // Broadcast to specific proposal watchers
        await hubContext.Clients.Group($"Proposal_{proposalId}")
            .SendAsync("ProposalStatusChanged", statusChange);
    }
}
