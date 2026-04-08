using System.Data;
using Agent.Backend.Models;

namespace Agent.Backend.Repositories;

/// <summary>
/// Interface for AuditLog repository.
/// </summary>
public interface IAuditLogRepository
{
    Task<long> CreateAsync(AuditLog log);
    Task<AuditLog?> GetByIdAsync(long id);
    Task<IEnumerable<AuditLog>> GetByEntityAsync(string entityType, int entityId);
    Task<IEnumerable<AuditLog>> GetByUserAsync(string userName, int limit = 50);
    Task<IEnumerable<AuditLog>> GetRecentAsync(int limit = 100);
    Task<int> GetCountAsync(DateTime? startDate = null, DateTime? endDate = null);
}
