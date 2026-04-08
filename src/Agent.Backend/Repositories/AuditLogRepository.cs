using System.Data;
using Dapper;
using Agent.Backend.Models;
using Microsoft.Data.SqlClient;

namespace Agent.Backend.Repositories;

/// <summary>
/// Repository for AuditLog using Dapper.
/// </summary>
public class AuditLogRepository : IAuditLogRepository
{
    private readonly string _connectionString;

    public AuditLogRepository(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    public async Task<long> CreateAsync(AuditLog log)
    {
        const string sql = @"
            INSERT INTO AuditLog (
                EntityType, EntityId, Action, PerformedBy, Timestamp,
                OldValue, NewValue, IpAddress, UserAgent
            )
            OUTPUT INSERTED.Id
            VALUES (
                @EntityType, @EntityId, @Action, @PerformedBy, @Timestamp,
                @OldValue, @NewValue, @IpAddress, @UserAgent
            )";

        using var connection = new SqlConnection(_connectionString);
        return await connection.ExecuteScalarAsync<long>(sql, log);
    }

    public async Task<AuditLog?> GetByIdAsync(long id)
    {
        const string sql = @"
            SELECT * FROM AuditLog 
            WHERE Id = @Id";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QuerySingleOrDefaultAsync<AuditLog>(sql, new { Id = id });
    }

    public async Task<IEnumerable<AuditLog>> GetByEntityAsync(string entityType, int entityId)
    {
        const string sql = @"
            SELECT * FROM AuditLog 
            WHERE EntityType = @EntityType AND EntityId = @EntityId 
            ORDER BY Timestamp DESC";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryAsync<AuditLog>(sql, new { EntityType = entityType, EntityId = entityId });
    }

    public async Task<IEnumerable<AuditLog>> GetByUserAsync(string userName, int limit = 50)
    {
        const string sql = @"
            SELECT TOP (@Limit) * FROM AuditLog 
            WHERE PerformedBy = @UserName 
            ORDER BY Timestamp DESC";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryAsync<AuditLog>(sql, new { UserName = userName, Limit = limit });
    }

    public async Task<IEnumerable<AuditLog>> GetRecentAsync(int limit = 100)
    {
        const string sql = @"
            SELECT TOP (@Limit) * FROM AuditLog 
            ORDER BY Timestamp DESC";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryAsync<AuditLog>(sql, new { Limit = limit });
    }

    public async Task<int> GetCountAsync(DateTime? startDate = null, DateTime? endDate = null)
    {
        var sql = "SELECT COUNT(*) FROM AuditLog WHERE 1=1";
        var parameters = new DynamicParameters();

        if (startDate.HasValue)
        {
            sql += " AND Timestamp >= @StartDate";
            parameters.Add("StartDate", startDate.Value);
        }

        if (endDate.HasValue)
        {
            sql += " AND Timestamp <= @EndDate";
            parameters.Add("EndDate", endDate.Value);
        }

        using var connection = new SqlConnection(_connectionString);
        return await connection.ExecuteScalarAsync<int>(sql, parameters);
    }
}
