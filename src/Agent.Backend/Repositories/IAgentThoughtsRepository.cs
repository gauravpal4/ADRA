using System.Data;
using Agent.Backend.Models;

namespace Agent.Backend.Repositories;

/// <summary>
/// Interface for AgentThoughts repository.
/// </summary>
public interface IAgentThoughtsRepository
{
    Task<long> CreateAsync(AgentThought thought);
    Task<AgentThought?> GetByIdAsync(long id);
    Task<IEnumerable<AgentThought>> GetByProposalIdAsync(int proposalId);
    Task<IEnumerable<AgentThought>> GetRecentAsync(int limit = 100);
    Task<IEnumerable<AgentThought>> GetByAgentNameAsync(string agentName, int limit = 50);
    Task<int> DeleteOlderThanAsync(DateTime cutoffDate);
}
