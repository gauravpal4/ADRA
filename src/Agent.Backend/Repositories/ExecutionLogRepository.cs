using System.Data;
using Dapper;
using Agent.Backend.Models;
using Microsoft.Data.SqlClient;

namespace Agent.Backend.Repositories;

/// <summary>
/// Repository for ExecutionLogs using Dapper.
/// </summary>
public class ExecutionLogRepository : IExecutionLogRepository
{
    private readonly string _connectionString;

    public ExecutionLogRepository(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    public async Task<int> CreateAsync(ExecutionLog log)
    {
        const string sql = @"
            INSERT INTO ExecutionLogs (
                ProposalId, Phase, TsqlExecuted,
                StartedAt, ExecutedBy, ServerName, DatabaseName,
                IsSuccess
            )
            OUTPUT INSERTED.Id
            VALUES (
                @ProposalId, @Phase, @TsqlExecuted,
                @StartedAt, @ExecutedBy, @ServerName, @DatabaseName,
                @IsSuccess
            )";

        using var connection = new SqlConnection(_connectionString);
        return await connection.ExecuteScalarAsync<int>(sql, log);
    }

    public async Task<ExecutionLog?> GetByIdAsync(int id)
    {
        const string sql = @"
            SELECT * FROM ExecutionLogs 
            WHERE Id = @Id";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QuerySingleOrDefaultAsync<ExecutionLog>(sql, new { Id = id });
    }

    public async Task<IEnumerable<ExecutionLog>> GetByProposalIdAsync(int proposalId)
    {
        const string sql = @"
            SELECT * FROM ExecutionLogs 
            WHERE ProposalId = @ProposalId 
            ORDER BY StartedAt DESC";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryAsync<ExecutionLog>(sql, new { ProposalId = proposalId });
    }

    public async Task<IEnumerable<ExecutionLog>> GetRecentAsync(int limit = 50)
    {
        const string sql = @"
            SELECT TOP (@Limit) * FROM ExecutionLogs 
            ORDER BY StartedAt DESC";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryAsync<ExecutionLog>(sql, new { Limit = limit });
    }

    public async Task<bool> UpdateCompletedAsync(int id, DateTime completedAt, int? rowsAffected = null)
    {
        const string sql = @"
            UPDATE ExecutionLogs 
            SET CompletedAt = @CompletedAt,
                RowsAffected = @RowsAffected,
                DurationMs = DATEDIFF(MILLISECOND, StartedAt, @CompletedAt)
            WHERE Id = @Id";

        using var connection = new SqlConnection(_connectionString);
        var affected = await connection.ExecuteAsync(sql, new
        {
            Id = id,
            CompletedAt = completedAt,
            RowsAffected = rowsAffected
        });
        return affected > 0;
    }

    public async Task<bool> MarkFailedAsync(int id, string errorMessage)
    {
        const string sql = @"
            UPDATE ExecutionLogs 
            SET IsSuccess = 0,
                ErrorMessage = @ErrorMessage,
                CompletedAt = @CompletedAt
            WHERE Id = @Id";

        using var connection = new SqlConnection(_connectionString);
        var affected = await connection.ExecuteAsync(sql, new
        {
            Id = id,
            ErrorMessage = errorMessage,
            CompletedAt = DateTime.UtcNow
        });
        return affected > 0;
    }
}
