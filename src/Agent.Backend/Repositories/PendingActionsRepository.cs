using System.Data;
using Dapper;
using Agent.Backend.Models;
using Microsoft.Data.SqlClient;

namespace Agent.Backend.Repositories;

/// <summary>
/// Repository for PendingActions using Dapper.
/// </summary>
public class PendingActionsRepository : IPendingActionsRepository
{
    private readonly string _connectionString;

    public PendingActionsRepository(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    public async Task<int> CreateAsync(PendingAction action)
    {
        const string sql = @"
            INSERT INTO PendingActions (
                TsqlCode, Reasoning, RollbackSql, RiskLevel, Status,
                TargetQuery, ExecutionPlan, EstimatedImpact,
                CreatedAt, CreatedBy
            )
            OUTPUT INSERTED.Id
            VALUES (
                @TsqlCode, @Reasoning, @RollbackSql, @RiskLevel, @Status,
                @TargetQuery, @ExecutionPlan, @EstimatedImpact,
                @CreatedAt, @CreatedBy
            )";

        using var connection = new SqlConnection(_connectionString);
        return await connection.ExecuteScalarAsync<int>(sql, action);
    }

    public async Task<PendingAction?> GetByIdAsync(int id)
    {
        const string sql = @"
            SELECT * FROM PendingActions 
            WHERE Id = @Id";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QuerySingleOrDefaultAsync<PendingAction>(sql, new { Id = id });
    }

    public async Task<IEnumerable<PendingAction>> GetAllAsync(string? status = null, string? riskLevel = null, int limit = 50)
    {
        var sql = "SELECT TOP (@Limit) * FROM PendingActions WHERE 1=1";
        var parameters = new DynamicParameters();
        parameters.Add("Limit", limit);

        if (!string.IsNullOrEmpty(status))
        {
            sql += " AND Status = @Status";
            parameters.Add("Status", status);
        }

        if (!string.IsNullOrEmpty(riskLevel))
        {
            sql += " AND RiskLevel = @RiskLevel";
            parameters.Add("RiskLevel", riskLevel);
        }

        sql += " ORDER BY CreatedAt DESC";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryAsync<PendingAction>(sql, parameters);
    }

    public async Task<IEnumerable<PendingAction>> GetPendingAsync()
    {
        const string sql = @"
            SELECT * FROM PendingActions 
            WHERE Status = 'pending' 
            ORDER BY CreatedAt DESC";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryAsync<PendingAction>(sql);
    }

    public async Task<bool> UpdateStatusAsync(int id, string newStatus)
    {
        const string sql = @"
            UPDATE PendingActions 
            SET Status = @Status 
            WHERE Id = @Id";

        using var connection = new SqlConnection(_connectionString);
        var rowsAffected = await connection.ExecuteAsync(sql, new { Id = id, Status = newStatus });
        return rowsAffected > 0;
    }

    public async Task<bool> MarkApprovedAsync(int id, string approverName, string? comments = null)
    {
        const string sql = @"
            UPDATE PendingActions 
            SET Status = 'approved',
                ApprovedBy = @ApprovedBy,
                ApprovedAt = @ApprovedAt,
                ApprovalComments = @ApprovalComments
            WHERE Id = @Id AND Status = 'pending'";

        using var connection = new SqlConnection(_connectionString);
        var rowsAffected = await connection.ExecuteAsync(sql, new
        {
            Id = id,
            ApprovedBy = approverName,
            ApprovedAt = DateTime.UtcNow,
            ApprovalComments = comments
        });
        return rowsAffected > 0;
    }

    public async Task<bool> MarkRejectedAsync(int id, string rejectorName, string reason)
    {
        const string sql = @"
            UPDATE PendingActions 
            SET Status = 'rejected',
                RejectedBy = @RejectedBy,
                RejectedAt = @RejectedAt,
                RejectionReason = @RejectionReason
            WHERE Id = @Id AND Status = 'pending'";

        using var connection = new SqlConnection(_connectionString);
        var rowsAffected = await connection.ExecuteAsync(sql, new
        {
            Id = id,
            RejectedBy = rejectorName,
            RejectedAt = DateTime.UtcNow,
            RejectionReason = reason
        });
        return rowsAffected > 0;
    }

    public async Task<bool> MarkExecutedAsync(int id, DateTime executedAt, int? durationMs = null)
    {
        const string sql = @"
            UPDATE PendingActions 
            SET Status = 'executed',
                ExecutedAt = @ExecutedAt,
                ExecutionDurationMs = @ExecutionDurationMs
            WHERE Id = @Id AND Status = 'approved'";

        using var connection = new SqlConnection(_connectionString);
        var rowsAffected = await connection.ExecuteAsync(sql, new
        {
            Id = id,
            ExecutedAt = executedAt,
            ExecutionDurationMs = durationMs
        });
        return rowsAffected > 0;
    }

    public async Task<bool> MarkRolledBackAsync(int id, string reason)
    {
        const string sql = @"
            UPDATE PendingActions 
            SET Status = 'rolled_back',
                RolledBackAt = @RolledBackAt,
                RollbackReason = @RollbackReason
            WHERE Id = @Id AND Status = 'executed'";

        using var connection = new SqlConnection(_connectionString);
        var rowsAffected = await connection.ExecuteAsync(sql, new
        {
            Id = id,
            RolledBackAt = DateTime.UtcNow,
            RollbackReason = reason
        });
        return rowsAffected > 0;
    }

    public async Task<int> GetCountAsync(string? status = null)
    {
        var sql = "SELECT COUNT(*) FROM PendingActions";

        if (!string.IsNullOrEmpty(status))
        {
            sql += " WHERE Status = @Status";
            using var connection = new SqlConnection(_connectionString);
            return await connection.ExecuteScalarAsync<int>(sql, new { Status = status });
        }
        else
        {
            using var connection = new SqlConnection(_connectionString);
            return await connection.ExecuteScalarAsync<int>(sql);
        }
    }
}
