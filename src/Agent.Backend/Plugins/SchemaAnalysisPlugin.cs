using System.ComponentModel;
using Agent.Backend.Models;
using Agent.Backend.Repositories;
using Microsoft.SemanticKernel;

namespace Agent.Backend.Plugins;

/// <summary>
/// Semantic Kernel plugin for analyzing database schema and generating optimization recommendations.
/// Helps agents understand table structures and suggest improvements.
/// </summary>
public class SchemaAnalysisPlugin
{
    private readonly IDatabaseMonitorRepository _monitorRepository;
    private readonly ILogger<SchemaAnalysisPlugin> _logger;

    public SchemaAnalysisPlugin(
        IDatabaseMonitorRepository monitorRepository,
        ILogger<SchemaAnalysisPlugin> logger)
    {
        _monitorRepository = monitorRepository;
        _logger = logger;
    }

    [KernelFunction("analyze_missing_indexes")]
    [Description("Analyzes a query to identify potential missing indexes based on WHERE, JOIN, and ORDER BY clauses")]
    public string AnalyzeMissingIndexes(
        [Description("The SQL query text to analyze")] string queryText,
        [Description("The main table being queried")] string tableName)
    {
        try
        {
            _logger.LogInformation("Analyzing potential missing indexes for table {TableName}", tableName);

            var results = new System.Text.StringBuilder();
            results.AppendLine($"Missing Index Analysis for: {tableName}");
            results.AppendLine();

            // Simple heuristic analysis (in production, use actual execution plan analysis)
            var suggestions = new List<string>();

            // Check for WHERE clause columns
            if (queryText.Contains("WHERE", StringComparison.OrdinalIgnoreCase))
            {
                var whereMatch = System.Text.RegularExpressions.Regex.Match(
                    queryText,
                    @"WHERE\s+(\w+)\s*=",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (whereMatch.Success)
                {
                    var column = whereMatch.Groups[1].Value;
                    suggestions.Add($"CREATE NONCLUSTERED INDEX IX_{tableName}_{column} ON {tableName}({column});");
                    results.AppendLine($"?? Detected WHERE clause on column '{column}'");
                    results.AppendLine($"   Consider creating an index on this column to avoid table scans.");
                }
            }

            // Check for JOIN columns
            if (queryText.Contains("JOIN", StringComparison.OrdinalIgnoreCase))
            {
                var joinMatch = System.Text.RegularExpressions.Regex.Match(
                    queryText,
                    @"ON\s+\w+\.(\w+)\s*=",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (joinMatch.Success)
                {
                    var column = joinMatch.Groups[1].Value;
                    results.AppendLine($"?? Detected JOIN on column '{column}'");
                    results.AppendLine($"   Consider creating an index on the join column for better performance.");
                }
            }

            // Check for ORDER BY columns
            if (queryText.Contains("ORDER BY", StringComparison.OrdinalIgnoreCase))
            {
                var orderMatch = System.Text.RegularExpressions.Regex.Match(
                    queryText,
                    @"ORDER\s+BY\s+(\w+)",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (orderMatch.Success)
                {
                    var column = orderMatch.Groups[1].Value;
                    results.AppendLine($"?? Detected ORDER BY on column '{column}'");
                    results.AppendLine($"   Consider including this column in an index to avoid sorting.");
                }
            }

            results.AppendLine();
            if (suggestions.Any())
            {
                results.AppendLine("Suggested Index Creations:");
                foreach (var suggestion in suggestions)
                {
                    results.AppendLine($"  {suggestion}");
                }
            }
            else
            {
                results.AppendLine("No obvious missing indexes detected.");
                results.AppendLine("Consider analyzing the actual execution plan for detailed insights.");
            }

            return results.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing missing indexes");
            return $"Error: {ex.Message}";
        }
    }

    [KernelFunction("suggest_covering_index")]
    [Description("Suggests a covering index based on a query's SELECT, WHERE, JOIN, and ORDER BY clauses")]
    public string SuggestCoveringIndex(
        [Description("The SQL query text")] string queryText,
        [Description("The main table name")] string tableName,
        [Description("The column(s) used in WHERE or JOIN (comma-separated)")] string keyColumns,
        [Description("The column(s) in SELECT that are not in the key (comma-separated)")] string? includeColumns = null)
    {
        try
        {
            _logger.LogInformation("Suggesting covering index for table {TableName}", tableName);

            var indexName = $"IX_{tableName}_{keyColumns.Replace(",", "_").Replace(" ", "")}";
            var createIndex = new System.Text.StringBuilder();

            createIndex.Append($"CREATE NONCLUSTERED INDEX {indexName} ");
            createIndex.Append($"ON {tableName}({keyColumns})");

            if (!string.IsNullOrWhiteSpace(includeColumns))
            {
                createIndex.Append($" INCLUDE ({includeColumns})");
            }

            createIndex.Append(";");

            var results = new System.Text.StringBuilder();
            results.AppendLine("Covering Index Suggestion:");
            results.AppendLine();
            results.AppendLine(createIndex.ToString());
            results.AppendLine();
            results.AppendLine("Benefits of this covering index:");
            results.AppendLine($"  ? Key column(s): {keyColumns} - Used for seeking/filtering");

            if (!string.IsNullOrWhiteSpace(includeColumns))
            {
                results.AppendLine($"  ? Include column(s): {includeColumns} - Avoids key lookups");
                results.AppendLine($"  ? All query data can be satisfied from the index (covering)");
            }

            results.AppendLine();
            results.AppendLine("Rollback SQL:");
            results.AppendLine($"DROP INDEX {indexName} ON {tableName};");

            return results.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error suggesting covering index");
            return $"Error: {ex.Message}";
        }
    }

    [KernelFunction("analyze_table_statistics")]
    [Description("Analyzes table statistics and suggests UPDATE STATISTICS if they are out of date")]
    public async Task<string> AnalyzeTableStatisticsAsync(
        [Description("The table name to analyze")] string tableName)
    {
        try
        {
            _logger.LogInformation("Analyzing statistics for table {TableName}", tableName);

            // Get table schema to understand size
            var schema = await _monitorRepository.GetTableSchemaAsync(tableName);

            if (schema == null)
            {
                return $"Table '{tableName}' not found.";
            }

            var results = new System.Text.StringBuilder();
            results.AppendLine($"Table Statistics Analysis: {tableName}");
            results.AppendLine();
            results.AppendLine($"Table Size: {schema.DataSizeMB:N2} MB");
            results.AppendLine($"Row Count: {schema.RowCount:N0} rows");
            results.AppendLine();

            // Simple heuristic: Large tables benefit from statistics updates
            if (schema.RowCount > 100000)
            {
                results.AppendLine("?? Recommendation: UPDATE STATISTICS");
                results.AppendLine($"   Table has {schema.RowCount:N0} rows. Statistics should be updated regularly.");
                results.AppendLine();
                results.AppendLine("Suggested TSQL:");
                results.AppendLine($"UPDATE STATISTICS {tableName} WITH FULLSCAN;");
                results.AppendLine();
                results.AppendLine("Why this helps:");
                results.AppendLine("  ? Ensures query optimizer has accurate cardinality estimates");
                results.AppendLine("  ? Leads to better execution plan choices");
                results.AppendLine("  ? Improves overall query performance");
                results.AppendLine();
                results.AppendLine("Risk Level: LOW");
                results.AppendLine("Impact: Minimal (read-only operation, may cause brief CPU spike)");
            }
            else
            {
                results.AppendLine("? Table is relatively small. Auto-update statistics should be sufficient.");
            }

            return results.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing table statistics");
            return $"Error: {ex.Message}";
        }
    }

    [KernelFunction("suggest_partitioning")]
    [Description("Analyzes if a table would benefit from partitioning based on size and query patterns")]
    public async Task<string> SuggestPartitioningAsync(
        [Description("The table name to analyze")] string tableName,
        [Description("The date/time column used for range queries (e.g., OrderDate, CreatedAt)")] string? dateColumn = null)
    {
        try
        {
            _logger.LogInformation("Analyzing partitioning opportunity for table {TableName}", tableName);

            var schema = await _monitorRepository.GetTableSchemaAsync(tableName);

            if (schema == null)
            {
                return $"Table '{tableName}' not found.";
            }

            var results = new System.Text.StringBuilder();
            results.AppendLine($"Partitioning Analysis: {tableName}");
            results.AppendLine();
            results.AppendLine($"Table Size: {schema.DataSizeMB:N2} MB");
            results.AppendLine($"Row Count: {schema.RowCount:N0} rows");
            results.AppendLine();

            // Heuristic: Tables > 10GB or > 10M rows benefit from partitioning
            var shouldPartition = schema.DataSizeMB > 10000 || schema.RowCount > 10000000;

            if (shouldPartition && !string.IsNullOrWhiteSpace(dateColumn))
            {
                results.AppendLine("?? Recommendation: IMPLEMENT TABLE PARTITIONING");
                results.AppendLine();
                results.AppendLine("Benefits:");
                results.AppendLine("  ? Faster queries with partition elimination");
                results.AppendLine("  ? Easier maintenance (sliding window for archival)");
                results.AppendLine("  ? Parallel query processing across partitions");
                results.AppendLine("  ? Better index maintenance performance");
                results.AppendLine();
                results.AppendLine("Suggested Implementation:");
                results.AppendLine($"-- Step 1: Create partition function");
                results.AppendLine($"CREATE PARTITION FUNCTION PF_{tableName}_{dateColumn} (datetime2)");
                results.AppendLine($"AS RANGE RIGHT FOR VALUES (");
                results.AppendLine($"  '2023-01-01', '2024-01-01', '2025-01-01', '2026-01-01'");
                results.AppendLine($");");
                results.AppendLine();
                results.AppendLine($"-- Step 2: Create partition scheme");
                results.AppendLine($"CREATE PARTITION SCHEME PS_{tableName}_{dateColumn}");
                results.AppendLine($"AS PARTITION PF_{tableName}_{dateColumn}");
                results.AppendLine($"ALL TO ([PRIMARY]);");
                results.AppendLine();
                results.AppendLine($"-- Step 3: Rebuild table on partition scheme");
                results.AppendLine($"-- (Requires table rebuild - HIGH RISK operation)");
                results.AppendLine();
                results.AppendLine("Risk Level: HIGH");
                results.AppendLine("?? Requires table rebuild and downtime");
                results.AppendLine("?? Test thoroughly in non-production first");
            }
            else if (shouldPartition)
            {
                results.AppendLine("?? Table size suggests partitioning could help.");
                results.AppendLine("However, a suitable date/time column is needed for range partitioning.");
                results.AppendLine();
                results.AppendLine("Please specify a date column (e.g., CreatedAt, OrderDate, TransactionDate)");
            }
            else
            {
                results.AppendLine("? Table is not large enough to benefit from partitioning.");
                results.AppendLine("Partitioning is recommended for tables > 10GB or > 10M rows.");
            }

            return results.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing partitioning opportunity");
            return $"Error: {ex.Message}";
        }
    }

    [KernelFunction("estimate_index_size")]
    [Description("Estimates the disk space required for a new index")]
    public async Task<string> EstimateIndexSizeAsync(
        [Description("The table name")] string tableName,
        [Description("Comma-separated list of columns in the index")] string columns,
        [Description("Is it a unique index?")] bool isUnique = false)
    {
        try
        {
            _logger.LogInformation("Estimating index size for {TableName}", tableName);

            var schema = await _monitorRepository.GetTableSchemaAsync(tableName);

            if (schema == null)
            {
                return $"Table '{tableName}' not found.";
            }

            // Rough estimation: 8-10 bytes per row for NONCLUSTERED index
            // Plus overhead for leaf pages
            var bytesPerRow = 10;
            var estimatedBytes = schema.RowCount * bytesPerRow;
            var estimatedMB = estimatedBytes / 1024.0 / 1024.0;

            var results = new System.Text.StringBuilder();
            results.AppendLine("Index Size Estimation:");
            results.AppendLine();
            results.AppendLine($"Table: {tableName}");
            results.AppendLine($"Current Rows: {schema.RowCount:N0}");
            results.AppendLine($"Index Columns: {columns}");
            results.AppendLine($"Unique: {(isUnique ? "Yes" : "No")}");
            results.AppendLine();
            results.AppendLine($"Estimated Index Size: ~{estimatedMB:N2} MB");
            results.AppendLine($"Current Table Size: {schema.DataSizeMB:N2} MB");
            results.AppendLine($"Index as % of Table: {(estimatedMB / (double)schema.DataSizeMB * 100):N1}%");
            results.AppendLine();
            results.AppendLine("Note: This is a rough estimate. Actual size may vary based on:");
            results.AppendLine("  - Column data types and sizes");
            results.AppendLine("  - Fill factor settings");
            results.AppendLine("  - INCLUDE columns");
            results.AppendLine("  - Index fragmentation over time");

            return results.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error estimating index size");
            return $"Error: {ex.Message}";
        }
    }
}
