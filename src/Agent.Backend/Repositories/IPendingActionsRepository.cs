using System.Data;
using Agent.Backend.Models;

namespace Agent.Backend.Repositories;

/// <summary>
/// Interface for PendingActions repository.
/// </summary>
public interface IPendingActionsRepository
{
    Task<int> CreateAsync(PendingAction action);
    Task<PendingAction?> GetByIdAsync(int id);
    Task<IEnumerable<PendingAction>> GetAllAsync(string? status = null, string? riskLevel = null, int limit = 50);
    Task<IEnumerable<PendingAction>> GetPendingAsync();
    Task<bool> UpdateStatusAsync(int id, string newStatus);
    Task<bool> MarkApprovedAsync(int id, string approverName, string? comments = null);
    Task<bool> MarkRejectedAsync(int id, string rejectorName, string reason);
    Task<bool> MarkExecutedAsync(int id, DateTime executedAt, int? durationMs = null);
    Task<bool> MarkRolledBackAsync(int id, string reason);
    Task<int> GetCountAsync(string? status = null);
}
