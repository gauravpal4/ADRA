using Agent.Backend.Configuration;
using Agent.Backend.Plugins;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace Agent.Backend.Agents;

/// <summary>
/// DBA Agent - Analyzes database performance and proposes optimizations.
/// This agent monitors slow queries, analyzes execution plans, and suggests indexes.
/// </summary>
public class DBAAgent
{
    private readonly Kernel _kernel;
    private readonly DatabaseMonitorPlugin _databasePlugin;
    private readonly ProposalPlugin _proposalPlugin;
    private readonly SchemaAnalysisPlugin _schemaPlugin;
    private readonly OpenAIOptions _openAIOptions;
    private readonly ILogger<DBAAgent> _logger;

    public DBAAgent(
        DatabaseMonitorPlugin databasePlugin,
        ProposalPlugin proposalPlugin,
        SchemaAnalysisPlugin schemaPlugin,
        IOptions<OpenAIOptions> openAIOptions,
        ILogger<DBAAgent> logger)
    {
        _databasePlugin = databasePlugin;
        _proposalPlugin = proposalPlugin;
        _schemaPlugin = schemaPlugin;
        _openAIOptions = openAIOptions.Value;
        _logger = logger;

        // Create Semantic Kernel with OpenAI
        var builder = Kernel.CreateBuilder()
            .AddOpenAIChatCompletion(
                modelId: _openAIOptions.ModelId,
                apiKey: _openAIOptions.ApiKey);

        _kernel = builder.Build();

        // Import plugins
        _kernel.ImportPluginFromObject(_databasePlugin, "database");
        _kernel.ImportPluginFromObject(_proposalPlugin, "proposals");
        _kernel.ImportPluginFromObject(_schemaPlugin, "schema");

        _logger.LogInformation("DBA Agent initialized with model {ModelId}", _openAIOptions.ModelId);
    }

    /// <summary>
    /// Analyzes a slow query and creates an optimization proposal.
    /// </summary>
    public async Task<DBAAnalysisResult> AnalyzeSlowQueryAsync(
        string queryId,
        string queryText,
        long cpuTimeMs,
        long logicalReads,
        long durationMs,
        int executionCount,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("DBA Agent analyzing query {QueryId}", queryId);

            // Record initial observation
            await _proposalPlugin.RecordThoughtAsync(
                "DBA",
                "observation",
                $"Analyzing expensive query: CPU={cpuTimeMs}ms, Reads={logicalReads}, Duration={durationMs}ms, Executions={executionCount}");

            // Create the analysis prompt
            var prompt = $@"
You are an expert SQL Server DBA. Analyze this slow query and propose optimizations.

Query ID: {queryId}
Query Text: {queryText}
Performance Metrics:
- Total CPU Time: {cpuTimeMs}ms
- Total Logical Reads: {logicalReads}
- Total Duration: {durationMs}ms
- Execution Count: {executionCount}
- Avg CPU per execution: {(executionCount > 0 ? cpuTimeMs / executionCount : 0)}ms
- Avg Reads per execution: {(executionCount > 0 ? logicalReads / executionCount : 0)}
- Avg Duration per execution: {(executionCount > 0 ? durationMs / executionCount : 0)}ms

Your task:
1. First, record your observation using proposals-record_thought (agentName='DBA', thoughtType='observation')
2. Analyze the query to identify the root cause of poor performance
3. Determine the main table being queried
4. Use schema-analyze_missing_indexes to identify missing indexes
5. If an index is needed, use schema-suggest_covering_index to generate optimized index SQL
6. Record your reasoning using proposals-record_thought (agentName='DBA', thoughtType='thought')
7. Create a proposal using proposals-create_proposal with:
   - Accurate T-SQL for creating the index
   - Detailed reasoning explaining why this optimization is needed
   - Correct rollback SQL (DROP INDEX)
   - Appropriate risk level (LOW for indexes, MEDIUM for statistics, HIGH for schema changes)
   - Estimated performance impact
8. Record the action using proposals-record_thought (agentName='DBA', thoughtType='action')

Respond with a summary of your analysis and the proposal ID created.
";

            var executionSettings = new OpenAIPromptExecutionSettings
            {
                MaxTokens = _openAIOptions.MaxTokens,
                Temperature = _openAIOptions.Temperature,
                ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions
            };

            // Invoke the kernel with automatic function calling
            var result = await _kernel.InvokePromptAsync(
                prompt,
                new KernelArguments(executionSettings));

            var response = result.ToString();

            _logger.LogInformation("DBA Agent analysis complete for query {QueryId}", queryId);

            return new DBAAnalysisResult
            {
                Success = true,
                QueryId = queryId,
                Analysis = response,
                RecommendedAction = ExtractRecommendation(response)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing query {QueryId}", queryId);

            return new DBAAnalysisResult
            {
                Success = false,
                QueryId = queryId,
                ErrorMessage = ex.Message
            };
        }
    }

    /// <summary>
    /// Performs a comprehensive database analysis and generates multiple proposals.
    /// </summary>
    public async Task<DBAAnalysisResult> AnalyzeDatabaseAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("DBA Agent starting comprehensive database analysis");

            await _proposalPlugin.RecordThoughtAsync(
                "DBA",
                "observation",
                "Starting comprehensive database analysis to identify optimization opportunities");

            var prompt = @"
You are an expert SQL Server DBA performing a comprehensive database analysis.

Your task:
1. Use database-check_database_health to verify the database is accessible
2. Use database-get_expensive_queries to get the top 5 slow queries (sortBy='cpu', topN=5)
3. For each slow query:
   a. Record an observation using proposals-record_thought
   b. Use schema-analyze_missing_indexes to identify optimization opportunities
   c. If an index is recommended, create a proposal using proposals-create_proposal
   d. Record your action using proposals-record_thought
4. Use proposals-get_proposal_count to see how many proposals were created
5. Summarize your findings and recommendations

Respond with:
- Database health status
- Number of expensive queries found
- Number of proposals created
- Summary of optimizations recommended
";

            var executionSettings = new OpenAIPromptExecutionSettings
            {
                MaxTokens = _openAIOptions.MaxTokens,
                Temperature = _openAIOptions.Temperature,
                ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions
            };

            var result = await _kernel.InvokePromptAsync(
                prompt,
                new KernelArguments(executionSettings));

            var response = result.ToString();

            _logger.LogInformation("DBA Agent comprehensive analysis complete");

            return new DBAAnalysisResult
            {
                Success = true,
                Analysis = response,
                RecommendedAction = "See analysis for details"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error performing comprehensive database analysis");

            return new DBAAnalysisResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    /// <summary>
    /// Analyzes a specific table and suggests optimizations.
    /// </summary>
    public async Task<DBAAnalysisResult> AnalyzeTableAsync(
        string tableName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("DBA Agent analyzing table {TableName}", tableName);

            await _proposalPlugin.RecordThoughtAsync(
                "DBA",
                "observation",
                $"Analyzing table {tableName} for optimization opportunities");

            var prompt = $@"
You are an expert SQL Server DBA analyzing a specific table.

Table: {tableName}

Your task:
1. Use database-get_table_schema to understand the table structure
2. Use schema-analyze_table_statistics to check if statistics need updating
3. Use schema-suggest_partitioning to see if the table should be partitioned
4. Record your thoughts using proposals-record_thought
5. If any optimization is needed, create proposals using proposals-create_proposal
6. Summarize your findings

Respond with a detailed analysis and any proposals created.
";

            var executionSettings = new OpenAIPromptExecutionSettings
            {
                MaxTokens = _openAIOptions.MaxTokens,
                Temperature = _openAIOptions.Temperature,
                ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions
            };

            var result = await _kernel.InvokePromptAsync(
                prompt,
                new KernelArguments(executionSettings));

            var response = result.ToString();

            _logger.LogInformation("DBA Agent table analysis complete for {TableName}", tableName);

            return new DBAAnalysisResult
            {
                Success = true,
                Analysis = response,
                RecommendedAction = ExtractRecommendation(response)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing table {TableName}", tableName);

            return new DBAAnalysisResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    private static string ExtractRecommendation(string response)
    {
        // Simple extraction - in production, you might use more sophisticated parsing
        if (response.Contains("CREATE INDEX", StringComparison.OrdinalIgnoreCase))
            return "Create missing index";
        if (response.Contains("UPDATE STATISTICS", StringComparison.OrdinalIgnoreCase))
            return "Update statistics";
        if (response.Contains("PARTITION", StringComparison.OrdinalIgnoreCase))
            return "Consider partitioning";

        return "No specific recommendation";
    }
}

/// <summary>
/// Result of DBA Agent analysis.
/// </summary>
public class DBAAnalysisResult
{
    public bool Success { get; set; }
    public string? QueryId { get; set; }
    public string? Analysis { get; set; }
    public string? RecommendedAction { get; set; }
    public string? ErrorMessage { get; set; }
}
