using Agent.Backend.Configuration;
using Agent.Backend.Plugins;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace Agent.Backend.Agents;

/// <summary>
/// Orchestrator Agent - Coordinates the multi-agent workflow.
/// This agent manages the interaction between DBA and Safety agents,
/// handles errors, and provides high-level summaries.
/// </summary>
public class OrchestratorAgent
{
    private readonly Kernel _kernel;
    private readonly DatabaseMonitorPlugin _databasePlugin;
    private readonly ProposalPlugin _proposalPlugin;
    private readonly DBAAgent _dbaAgent;
    private readonly SafetyAgent _safetyAgent;
    private readonly OpenAIOptions _openAIOptions;
    private readonly ILogger<OrchestratorAgent> _logger;

    public OrchestratorAgent(
        DatabaseMonitorPlugin databasePlugin,
        ProposalPlugin proposalPlugin,
        DBAAgent dbaAgent,
        SafetyAgent safetyAgent,
        IOptions<OpenAIOptions> openAIOptions,
        ILogger<OrchestratorAgent> logger)
    {
        _databasePlugin = databasePlugin;
        _proposalPlugin = proposalPlugin;
        _dbaAgent = dbaAgent;
        _safetyAgent = safetyAgent;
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

        _logger.LogInformation("Orchestrator Agent initialized with model {ModelId}", _openAIOptions.ModelId);
    }

    /// <summary>
    /// Orchestrates the complete database optimization workflow.
    /// </summary>
    public async Task<OrchestrationResult> OrchestrateOptimizationWorkflowAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Orchestrator starting optimization workflow");

            await _proposalPlugin.RecordThoughtAsync(
                "Orchestrator",
                "action",
                "?? Starting autonomous database optimization workflow");

            var workflow = new List<string>();

            // Step 1: Check database health
            _logger.LogInformation("Step 1: Checking database health");
            workflow.Add("Step 1: Checking database health...");

            var healthCheck = await _databasePlugin.CheckDatabaseHealthAsync();
            workflow.Add($"Result: {(healthCheck.Contains("HEALTHY") ? "? Database is healthy" : "? Health issues detected")}");

            if (!healthCheck.Contains("HEALTHY"))
            {
                await _proposalPlugin.RecordThoughtAsync(
                    "Orchestrator",
                    "validation",
                    "?? Database health check failed. Aborting workflow.");

                return new OrchestrationResult
                {
                    Success = false,
                    WorkflowSteps = workflow,
                    Summary = "Database health check failed. Please resolve health issues before continuing."
                };
            }

            // Step 2: DBA Agent analyzes database
            _logger.LogInformation("Step 2: DBA Agent analyzing database");
            workflow.Add("Step 2: DBA Agent analyzing database for slow queries...");

            var dbaAnalysis = await _dbaAgent.AnalyzeDatabaseAsync(cancellationToken);
            workflow.Add($"Result: {(dbaAnalysis.Success ? $"? Analysis complete" : "? Analysis failed")}");

            if (!dbaAnalysis.Success)
            {
                workflow.Add($"Error: {dbaAnalysis.ErrorMessage}");
                return new OrchestrationResult
                {
                    Success = false,
                    WorkflowSteps = workflow,
                    Summary = "DBA analysis failed"
                };
            }

            // Step 3: Get pending proposals count
            _logger.LogInformation("Step 3: Checking for new proposals");
            workflow.Add("Step 3: Checking for new proposals created by DBA Agent...");

            var proposalCount = await _proposalPlugin.GetProposalCountAsync("pending");
            workflow.Add($"Result: {proposalCount}");

            // Step 4: Safety Agent validates proposals
            _logger.LogInformation("Step 4: Safety Agent validating proposals");
            workflow.Add("Step 4: Safety Agent validating proposals...");

            var safetyValidation = await _safetyAgent.ValidatePendingProposalsAsync(cancellationToken);
            workflow.Add($"Result: {(safetyValidation.Success ? "? Validation complete" : "? Validation failed")}");

            // Step 5: Generate summary
            _logger.LogInformation("Step 5: Generating summary");
            workflow.Add("Step 5: Generating executive summary...");

            var summary = await GenerateSummaryAsync(dbaAnalysis, safetyValidation, cancellationToken);
            workflow.Add($"Result: ? Summary generated");

            await _proposalPlugin.RecordThoughtAsync(
                "Orchestrator",
                "action",
                $"? Workflow complete. Summary: {summary.Substring(0, Math.Min(200, summary.Length))}...");

            _logger.LogInformation("Orchestrator workflow completed successfully");

            return new OrchestrationResult
            {
                Success = true,
                WorkflowSteps = workflow,
                Summary = summary,
                ProposalsCreated = ExtractProposalCount(proposalCount),
                DBAAnalysis = dbaAnalysis.Analysis,
                SafetyValidation = safetyValidation.Summary
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in orchestration workflow");

            await _proposalPlugin.RecordThoughtAsync(
                "Orchestrator",
                "validation",
                $"? Workflow error: {ex.Message}");

            return new OrchestrationResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    /// <summary>
    /// Orchestrates optimization for a specific query.
    /// </summary>
    public async Task<OrchestrationResult> OptimizeQueryAsync(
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
            _logger.LogInformation("Orchestrator optimizing query {QueryId}", queryId);

            await _proposalPlugin.RecordThoughtAsync(
                "Orchestrator",
                "action",
                $"?? Starting optimization workflow for query {queryId}");

            var workflow = new List<string>();

            // Step 1: DBA Agent analyzes the query
            workflow.Add($"Step 1: DBA Agent analyzing query {queryId}...");

            var dbaAnalysis = await _dbaAgent.AnalyzeSlowQueryAsync(
                queryId,
                queryText,
                cpuTimeMs,
                logicalReads,
                durationMs,
                executionCount,
                cancellationToken);

            workflow.Add($"Result: {(dbaAnalysis.Success ? "? Analysis complete" : "? Analysis failed")}");

            if (!dbaAnalysis.Success)
            {
                return new OrchestrationResult
                {
                    Success = false,
                    WorkflowSteps = workflow,
                    ErrorMessage = dbaAnalysis.ErrorMessage
                };
            }

            // Step 2: Extract proposal ID from DBA analysis
            var proposalId = ExtractProposalId(dbaAnalysis.Analysis);

            if (proposalId.HasValue)
            {
                // Step 3: Safety Agent validates the proposal
                workflow.Add($"Step 2: Safety Agent validating proposal #{proposalId}...");

                var safetyValidation = await _safetyAgent.ValidateProposalAsync(proposalId.Value, cancellationToken);
                workflow.Add($"Result: {(safetyValidation.IsApproved ? "? APPROVED" : "? REJECTED")}");

                // Step 4: Generate summary
                var summary = await GenerateQueryOptimizationSummaryAsync(
                    queryId,
                    dbaAnalysis,
                    safetyValidation,
                    cancellationToken);

                await _proposalPlugin.RecordThoughtAsync(
                    "Orchestrator",
                    "action",
                    $"? Query optimization workflow complete for {queryId}");

                return new OrchestrationResult
                {
                    Success = true,
                    WorkflowSteps = workflow,
                    Summary = summary,
                    ProposalsCreated = 1,
                    DBAAnalysis = dbaAnalysis.Analysis,
                    SafetyValidation = safetyValidation.ValidationReport
                };
            }
            else
            {
                workflow.Add("No proposal was created - optimization may not be needed");

                return new OrchestrationResult
                {
                    Success = true,
                    WorkflowSteps = workflow,
                    Summary = "Query analyzed but no optimization proposal was created",
                    ProposalsCreated = 0
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error optimizing query {QueryId}", queryId);

            await _proposalPlugin.RecordThoughtAsync(
                "Orchestrator",
                "validation",
                $"? Query optimization error for {queryId}: {ex.Message}");

            return new OrchestrationResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    /// <summary>
    /// Generates an executive summary of the optimization workflow.
    /// </summary>
    private async Task<string> GenerateSummaryAsync(
        DBAAnalysisResult dbaAnalysis,
        BatchValidationResult safetyValidation,
        CancellationToken cancellationToken)
    {
        var prompt = $@"
You are an executive reporting assistant. Create a concise summary of the database optimization workflow.

DBA Analysis Results:
{dbaAnalysis.Analysis}

Safety Validation Results:
{safetyValidation.Summary}

Create an executive summary that includes:
1. Number of slow queries identified
2. Number of optimization proposals created
3. Safety validation results
4. Recommended next steps (human approval)
5. Overall database health status

Keep it concise (2-3 paragraphs max).
";

        var executionSettings = new OpenAIPromptExecutionSettings
        {
            MaxTokens = 500,
            Temperature = 0.5
        };

        var result = await _kernel.InvokePromptAsync(
            prompt,
            new KernelArguments(executionSettings));

        return result.ToString();
    }

    private async Task<string> GenerateQueryOptimizationSummaryAsync(
        string queryId,
        DBAAnalysisResult dbaAnalysis,
        SafetyValidationResult safetyValidation,
        CancellationToken cancellationToken)
    {
        var prompt = $@"
Create a summary of the query optimization workflow.

Query ID: {queryId}
DBA Analysis: {dbaAnalysis.Analysis}
Safety Validation: {safetyValidation.ValidationReport}
Approved: {(safetyValidation.IsApproved ? "Yes" : "No")}

Summarize in 2-3 sentences.
";

        var executionSettings = new OpenAIPromptExecutionSettings
        {
            MaxTokens = 300,
            Temperature = 0.5
        };

        var result = await _kernel.InvokePromptAsync(
            prompt,
            new KernelArguments(executionSettings));

        return result.ToString();
    }

    private static int ExtractProposalCount(string proposalCountText)
    {
        // Extract number from text like "Proposals with status 'pending': 3"
        var match = System.Text.RegularExpressions.Regex.Match(proposalCountText, @"\d+");
        return match.Success ? int.Parse(match.Value) : 0;
    }

    private static int? ExtractProposalId(string? analysisText)
    {
        if (string.IsNullOrWhiteSpace(analysisText))
            return null;

        // Look for patterns like "Proposal #5" or "proposal 5"
        var match = System.Text.RegularExpressions.Regex.Match(
            analysisText,
            @"[Pp]roposal\s*#?(\d+)",
            System.Text.RegularExpressions.RegexOptions.Multiline);

        return match.Success ? int.Parse(match.Groups[1].Value) : null;
    }
}

/// <summary>
/// Result of orchestration workflow.
/// </summary>
public class OrchestrationResult
{
    public bool Success { get; set; }
    public List<string> WorkflowSteps { get; set; } = new();
    public string? Summary { get; set; }
    public int ProposalsCreated { get; set; }
    public string? DBAAnalysis { get; set; }
    public string? SafetyValidation { get; set; }
    public string? ErrorMessage { get; set; }
}
