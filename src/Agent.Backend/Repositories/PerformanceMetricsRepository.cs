using System.Data;
using Dapper;
using Agent.Backend.Models;
using Microsoft.Data.SqlClient;

namespace Agent.Backend.Repositories;

/// <summary>
/// Repository for PerformanceMetrics using Dapper.
/// </summary>
public class PerformanceMetricsRepository : IPerformanceMetricsRepository
{
    private readonly string _connectionString;

    public PerformanceMetricsRepository(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    public async Task<int> CreateAsync(PerformanceMetric metric)
    {
        const string sql = @"
            INSERT INTO PerformanceMetrics (
                ProposalId, Phase, QueryId, QueryText,
                CpuTimeMs, LogicalReads, PhysicalReads, DurationMs, ExecutionCount,
                PlanHandle, QueryPlan, CapturedAt
            )
            OUTPUT INSERTED.Id
            VALUES (
                @ProposalId, @Phase, @QueryId, @QueryText,
                @CpuTimeMs, @LogicalReads, @PhysicalReads, @DurationMs, @ExecutionCount,
                @PlanHandle, @QueryPlan, @CapturedAt
            )";

        using var connection = new SqlConnection(_connectionString);
        return await connection.ExecuteScalarAsync<int>(sql, metric);
    }

    public async Task<PerformanceMetric?> GetByIdAsync(int id)
    {
        const string sql = @"
            SELECT * FROM PerformanceMetrics 
            WHERE Id = @Id";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QuerySingleOrDefaultAsync<PerformanceMetric>(sql, new { Id = id });
    }

    public async Task<IEnumerable<PerformanceMetric>> GetByProposalIdAsync(int proposalId)
    {
        const string sql = @"
            SELECT * FROM PerformanceMetrics 
            WHERE ProposalId = @ProposalId 
            ORDER BY CapturedAt ASC";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryAsync<PerformanceMetric>(sql, new { ProposalId = proposalId });
    }

    public async Task<PerformanceMetric?> GetBaselineAsync(int proposalId)
    {
        const string sql = @"
            SELECT TOP 1 * FROM PerformanceMetrics 
            WHERE ProposalId = @ProposalId AND Phase = 'baseline' 
            ORDER BY CapturedAt DESC";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QuerySingleOrDefaultAsync<PerformanceMetric>(sql, new { ProposalId = proposalId });
    }

    public async Task<PerformanceMetric?> GetCurrentAsync(int proposalId)
    {
        const string sql = @"
            SELECT TOP 1 * FROM PerformanceMetrics 
            WHERE ProposalId = @ProposalId AND Phase = 'current' 
            ORDER BY CapturedAt DESC";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QuerySingleOrDefaultAsync<PerformanceMetric>(sql, new { ProposalId = proposalId });
    }

    public async Task<PerformanceComparison?> GetComparisonAsync(int proposalId)
    {
        const string sql = @"
            SELECT 
                @ProposalId AS ProposalId,
                baseline.CpuTimeMs AS BaselineCpuMs,
                baseline.LogicalReads AS BaselineReads,
                baseline.DurationMs AS BaselineDurationMs,
                current.CpuTimeMs AS CurrentCpuMs,
                current.LogicalReads AS CurrentReads,
                current.DurationMs AS CurrentDurationMs,
                CAST((baseline.CpuTimeMs - current.CpuTimeMs) * 100.0 / NULLIF(baseline.CpuTimeMs, 0) AS DECIMAL(5,2)) AS CpuReductionPct,
                CAST((baseline.LogicalReads - current.LogicalReads) * 100.0 / NULLIF(baseline.LogicalReads, 0) AS DECIMAL(5,2)) AS ReadsReductionPct,
                CAST((baseline.DurationMs - current.DurationMs) * 100.0 / NULLIF(baseline.DurationMs, 0) AS DECIMAL(5,2)) AS DurationReductionPct,
                CASE 
                    WHEN current.DurationMs < baseline.DurationMs THEN 'Improved'
                    WHEN current.DurationMs > baseline.DurationMs * 1.1 THEN 'Degraded'
                    ELSE 'NoChange'
                END AS PerformanceStatus
            FROM 
                (SELECT * FROM PerformanceMetrics WHERE ProposalId = @ProposalId AND Phase = 'baseline') baseline
            LEFT JOIN 
                (SELECT * FROM PerformanceMetrics WHERE ProposalId = @ProposalId AND Phase = 'current') current
            ON 1=1";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QuerySingleOrDefaultAsync<PerformanceComparison>(sql, new { ProposalId = proposalId });
    }
}
