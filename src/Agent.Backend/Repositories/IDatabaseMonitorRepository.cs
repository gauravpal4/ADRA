using System.Data;
using Agent.Backend.Models;

namespace Agent.Backend.Repositories;

/// <summary>
/// Interface for database monitoring operations (DMV queries).
/// </summary>
public interface IDatabaseMonitorRepository
{
    Task<IEnumerable<QueryStats>> GetTopExpensiveQueriesAsync(string sortBy = "cpu", int topN = 10);
    Task<TableSchema?> GetTableSchemaAsync(string tableName);
    Task<bool> TestConnectionAsync();
    Task<HealthStatus> GetHealthStatusAsync();
}
