using System.Data;
using Agent.Backend.Models;

namespace Agent.Backend.Repositories;

/// <summary>
/// Interface for ExecutionLogs repository.
/// </summary>
public interface IExecutionLogRepository
{
    Task<int> CreateAsync(ExecutionLog log);
    Task<ExecutionLog?> GetByIdAsync(int id);
    Task<IEnumerable<ExecutionLog>> GetByProposalIdAsync(int proposalId);
    Task<IEnumerable<ExecutionLog>> GetRecentAsync(int limit = 50);
    Task<bool> UpdateCompletedAsync(int id, DateTime completedAt, int? rowsAffected = null);
    Task<bool> MarkFailedAsync(int id, string errorMessage);
}
