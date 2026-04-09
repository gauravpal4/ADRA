using System.ComponentModel;
using Agent.Backend.Models;
using Agent.Backend.Repositories;
using Microsoft.SemanticKernel;

namespace Agent.Backend.Plugins;

/// <summary>
/// Semantic Kernel plugin for monitoring database performance using DMVs.
/// Provides functions that AI agents can call to detect slow queries.
/// </summary>
public class DatabaseMonitorPlugin
{
    private readonly IDatabaseMonitorRepository _monitorRepository;
    private readonly ILogger<DatabaseMonitorPlugin> _logger;

    public DatabaseMonitorPlugin(
        IDatabaseMonitorRepository monitorRepository,
        ILogger<DatabaseMonitorPlugin> logger)
    {
        _monitorRepository = monitorRepository;
        _logger = logger;
    }

    [KernelFunction("get_expensive_queries")]
    [Description("Gets the top N most expensive queries from the production database based on CPU time, logical reads, or duration")]
    public async Task<string> GetExpensiveQueriesAsync(
        [Description("How to sort the queries: 'cpu', 'reads', or 'duration'")] string sortBy = "cpu",
        [Description("Number of queries to return (1-20)")] int topN = 10)
    {
        try
        {
            _logger.LogInformation("Getting top {TopN} expensive queries sorted by {SortBy}", topN, sortBy);

            var queries = await _monitorRepository.GetTopExpensiveQueriesAsync(sortBy, topN);
            var queryList = queries.ToList();

            if (!queryList.Any())
            {
                return "No expensive queries found.";
            }

            var results = new System.Text.StringBuilder();
            results.AppendLine($"Found {queryList.Count} expensive queries:\n");

            foreach (var query in queryList)
            {
                results.AppendLine($"Query ID: {query.QueryId}");
                results.AppendLine($"SQL: {query.QueryText.Substring(0, Math.Min(200, query.QueryText.Length))}...");
                results.AppendLine($"Metrics:");
                results.AppendLine($"  - Total CPU Time: {query.TotalCpuTimeMs:N0}ms (Avg: {query.AvgCpuTimeMs:N0}ms)");
                results.AppendLine($"  - Total Logical Reads: {query.TotalLogicalReads:N0} (Avg: {query.AvgLogicalReads:N0})");
                results.AppendLine($"  - Total Duration: {query.TotalDurationMs:N0}ms (Avg: {query.AvgDurationMs:N0}ms)");
                results.AppendLine($"  - Execution Count: {query.ExecutionCount:N0}");
                results.AppendLine($"  - Last Executed: {query.LastExecuted:yyyy-MM-dd HH:mm:ss}");
                results.AppendLine();
            }

            return results.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting expensive queries");
            return $"Error: {ex.Message}";
        }
    }

    [KernelFunction("get_table_schema")]
    [Description("Gets detailed schema information for a database table including columns, data types, indexes, and size")]
    public async Task<string> GetTableSchemaAsync(
        [Description("The table name to inspect (e.g., 'dbo.Orders' or 'Products')")] string tableName)
    {
        try
        {
            _logger.LogInformation("Getting schema for table {TableName}", tableName);

            var schema = await _monitorRepository.GetTableSchemaAsync(tableName);

            if (schema == null)
            {
                return $"Table '{tableName}' not found.";
            }

            var results = new System.Text.StringBuilder();
            results.AppendLine($"Table: {schema.SchemaName}.{schema.TableName}");
            results.AppendLine($"Size: {schema.DataSizeMB:N2} MB");
            results.AppendLine($"Row Count: {schema.RowCount:N0}");
            results.AppendLine();

            results.AppendLine("Columns:");
            foreach (var column in schema.Columns)
            {
                var pkIndicator = column.IsPrimaryKey ? " [PK]" : "";
                var identityIndicator = column.IsIdentity ? " [IDENTITY]" : "";
                var nullIndicator = column.IsNullable ? "NULL" : "NOT NULL";
                results.AppendLine($"  - {column.Name} {column.DataType}({column.MaxLength}) {nullIndicator}{pkIndicator}{identityIndicator}");
            }
            results.AppendLine();

            results.AppendLine("Indexes:");
            foreach (var index in schema.Indexes)
            {
                var uniqueIndicator = index.IsUnique ? " [UNIQUE]" : "";
                results.AppendLine($"  - {index.Name} ({index.Type}){uniqueIndicator}");
                results.AppendLine($"    Columns: {index.Columns}");
            }

            return results.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting table schema for {TableName}", tableName);
            return $"Error: {ex.Message}";
        }
    }

    [KernelFunction("check_database_health")]
    [Description("Checks if the production database is healthy and accessible")]
    public async Task<string> CheckDatabaseHealthAsync()
    {
        try
        {
            _logger.LogInformation("Checking database health");

            var health = await _monitorRepository.GetHealthStatusAsync();

            var results = new System.Text.StringBuilder();
            results.AppendLine($"Database Health: {(health.IsHealthy ? "HEALTHY" : "UNHEALTHY")}");
            results.AppendLine($"Checked At: {health.CheckedAt:yyyy-MM-dd HH:mm:ss}");
            results.AppendLine();

            results.AppendLine("Health Checks:");
            foreach (var check in health.Checks)
            {
                var status = check.Value ? "? PASS" : "? FAIL";
                results.AppendLine($"  - {check.Key}: {status}");
            }

            if (health.Errors.Any())
            {
                results.AppendLine();
                results.AppendLine("Errors:");
                foreach (var error in health.Errors)
                {
                    results.AppendLine($"  - {error}");
                }
            }

            return results.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking database health");
            return $"Error: {ex.Message}";
        }
    }

    [KernelFunction("analyze_query_performance")]
    [Description("Analyzes a specific query's performance metrics to determine if optimization is needed")]
    public string AnalyzeQueryPerformance(
        [Description("The query ID to analyze")] string queryId,
        [Description("Total CPU time in milliseconds")] long cpuTimeMs,
        [Description("Total logical reads")] long logicalReads,
        [Description("Total duration in milliseconds")] long durationMs,
        [Description("Number of executions")] int executionCount)
    {
        try
        {
            _logger.LogInformation("Analyzing performance for query {QueryId}", queryId);

            var avgCpu = executionCount > 0 ? cpuTimeMs / executionCount : 0;
            var avgReads = executionCount > 0 ? logicalReads / executionCount : 0;
            var avgDuration = executionCount > 0 ? durationMs / executionCount : 0;

            var results = new System.Text.StringBuilder();
            results.AppendLine($"Query Performance Analysis for: {queryId}");
            results.AppendLine();
            results.AppendLine("Total Metrics:");
            results.AppendLine($"  - CPU Time: {cpuTimeMs:N0}ms");
            results.AppendLine($"  - Logical Reads: {logicalReads:N0}");
            results.AppendLine($"  - Duration: {durationMs:N0}ms");
            results.AppendLine($"  - Executions: {executionCount:N0}");
            results.AppendLine();
            results.AppendLine("Average Per Execution:");
            results.AppendLine($"  - CPU Time: {avgCpu:N0}ms");
            results.AppendLine($"  - Logical Reads: {avgReads:N0}");
            results.AppendLine($"  - Duration: {avgDuration:N0}ms");
            results.AppendLine();

            // Thresholds (configurable)
            var isCpuExpensive = avgCpu > 1000; // > 1 second avg CPU
            var isReadsExpensive = avgReads > 10000; // > 10,000 reads avg
            var isDurationExpensive = avgDuration > 500; // > 500ms avg

            results.AppendLine("Optimization Recommendations:");
            if (isCpuExpensive)
            {
                results.AppendLine("  ?? HIGH CPU TIME: Query is CPU-intensive. Consider:");
                results.AppendLine("     - Adding indexes to reduce table scans");
                results.AppendLine("     - Simplifying complex calculations");
                results.AppendLine("     - Breaking into smaller queries");
            }
            if (isReadsExpensive)
            {
                results.AppendLine("  ?? HIGH LOGICAL READS: Query is reading many pages. Consider:");
                results.AppendLine("     - Adding covering indexes");
                results.AppendLine("     - Reducing result set size");
                results.AppendLine("     - Using indexed views");
            }
            if (isDurationExpensive)
            {
                results.AppendLine("  ?? LONG DURATION: Query is slow. Consider:");
                results.AppendLine("     - Checking for missing indexes");
                results.AppendLine("     - Analyzing execution plan");
                results.AppendLine("     - Looking for blocking/locking issues");
            }

            if (!isCpuExpensive && !isReadsExpensive && !isDurationExpensive)
            {
                results.AppendLine("  ? Performance looks acceptable. No immediate optimization needed.");
            }

            return results.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing query performance");
            return $"Error: {ex.Message}";
        }
    }
}
