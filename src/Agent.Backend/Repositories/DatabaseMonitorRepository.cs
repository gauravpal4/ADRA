using System.Data;
using Dapper;
using Agent.Backend.Models;
using Microsoft.Data.SqlClient;

namespace Agent.Backend.Repositories;

/// <summary>
/// Repository for database monitoring operations (DMV queries).
/// </summary>
public class DatabaseMonitorRepository : IDatabaseMonitorRepository
{
    private readonly string _productionConnectionString;

    public DatabaseMonitorRepository(string productionConnectionString)
    {
        _productionConnectionString = productionConnectionString ?? throw new ArgumentNullException(nameof(productionConnectionString));
    }

    public async Task<IEnumerable<QueryStats>> GetTopExpensiveQueriesAsync(string sortBy = "cpu", int topN = 10)
    {
        var orderByClause = sortBy.ToLowerInvariant() switch
        {
            "reads" => "qs.total_logical_reads DESC",
            "duration" => "qs.total_elapsed_time DESC",
            _ => "qs.total_worker_time DESC" // Default to CPU
        };

        var sql = $@"
            SELECT TOP (@TopN)
                CONVERT(VARCHAR(100), HASHBYTES('MD5', qt.text), 2) AS QueryId,
                CAST(qt.text AS NVARCHAR(MAX)) AS QueryText,
                qs.total_worker_time / 1000 AS TotalCpuTimeMs,
                qs.total_logical_reads AS TotalLogicalReads,
                qs.total_physical_reads AS TotalPhysicalReads,
                qs.total_elapsed_time / 1000 AS TotalDurationMs,
                qs.execution_count AS ExecutionCount,
                qs.total_worker_time / qs.execution_count / 1000 AS AvgCpuTimeMs,
                qs.total_logical_reads / qs.execution_count AS AvgLogicalReads,
                qs.total_elapsed_time / qs.execution_count / 1000 AS AvgDurationMs,
                CAST(qp.query_plan AS NVARCHAR(MAX)) AS ExecutionPlan,
                qs.plan_handle AS PlanHandle,
                qs.last_execution_time AS LastExecuted
            FROM sys.dm_exec_query_stats qs
            CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) qt
            CROSS APPLY sys.dm_exec_query_plan(qs.plan_handle) qp
            WHERE qt.text NOT LIKE '%sys.dm_exec_query_stats%'
            ORDER BY {orderByClause}";

        using var connection = new SqlConnection(_productionConnectionString);
        return await connection.QueryAsync<QueryStats>(sql, new { TopN = topN });
    }

    public async Task<TableSchema?> GetTableSchemaAsync(string tableName)
    {
        // Parse schema and table name
        var parts = tableName.Split('.');
        var schemaName = parts.Length > 1 ? parts[0] : "dbo";
        var objectName = parts.Length > 1 ? parts[1] : parts[0];

        // Get columns
        const string columnsSql = @"
            SELECT 
                c.name AS Name,
                t.name AS DataType,
                c.max_length AS MaxLength,
                c.is_nullable AS IsNullable,
                c.is_identity AS IsIdentity,
                CASE WHEN pk.column_id IS NOT NULL THEN 1 ELSE 0 END AS IsPrimaryKey
            FROM sys.columns c
            INNER JOIN sys.types t ON c.user_type_id = t.user_type_id
            LEFT JOIN (
                SELECT ic.object_id, ic.column_id
                FROM sys.index_columns ic
                INNER JOIN sys.indexes i ON ic.object_id = i.object_id AND ic.index_id = i.index_id
                WHERE i.is_primary_key = 1
            ) pk ON c.object_id = pk.object_id AND c.column_id = pk.column_id
            WHERE c.object_id = OBJECT_ID(@TableName)
            ORDER BY c.column_id";

        // Get indexes
        const string indexesSql = @"
            SELECT 
                i.name AS Name,
                i.type_desc AS Type,
                STRING_AGG(c.name, ', ') WITHIN GROUP (ORDER BY ic.key_ordinal) AS Columns,
                i.is_unique AS IsUnique
            FROM sys.indexes i
            INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
            INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
            WHERE i.object_id = OBJECT_ID(@TableName)
            GROUP BY i.index_id, i.name, i.type_desc, i.is_unique
            ORDER BY i.index_id";

        // Get table size
        const string sizeSql = @"
            SELECT 
                SUM(a.total_pages) * 8 / 1024.0 AS DataSizeMB,
                SUM(p.rows) AS RowCount
            FROM sys.partitions p
            INNER JOIN sys.allocation_units a ON p.partition_id = a.container_id
            WHERE p.object_id = OBJECT_ID(@TableName) AND p.index_id IN (0, 1)";

        using var connection = new SqlConnection(_productionConnectionString);

        var columns = await connection.QueryAsync<ColumnInfo>(columnsSql, new { TableName = tableName });
        var indexes = await connection.QueryAsync<IndexInfo>(indexesSql, new { TableName = tableName });
        var sizeResult = await connection.QuerySingleOrDefaultAsync<(decimal DataSizeMB, long RowCount)>(sizeSql, new { TableName = tableName });

        if (!columns.Any())
            return null;

        return new TableSchema
        {
            TableName = objectName,
            SchemaName = schemaName,
            Columns = columns.ToList(),
            Indexes = indexes.ToList(),
            DataSizeMB = sizeResult.DataSizeMB,
            RowCount = sizeResult.RowCount
        };
    }

    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            using var connection = new SqlConnection(_productionConnectionString);
            await connection.OpenAsync();
            return connection.State == ConnectionState.Open;
        }
        catch
        {
            return false;
        }
    }

    public async Task<HealthStatus> GetHealthStatusAsync()
    {
        var status = new HealthStatus();

        try
        {
            using var connection = new SqlConnection(_productionConnectionString);
            await connection.OpenAsync();

            status.Checks["database-connection"] = connection.State == ConnectionState.Open;

            // Check if we can query DMVs
            var dmvCheck = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM sys.dm_exec_query_stats");
            status.Checks["dmv-access"] = dmvCheck >= 0;

            status.IsHealthy = status.Checks.Values.All(v => v);
        }
        catch (Exception ex)
        {
            status.IsHealthy = false;
            status.Errors.Add(ex.Message);
        }

        return status;
    }
}
