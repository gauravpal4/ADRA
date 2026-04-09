using Agent.Backend.Configuration;
using Agent.Backend.Plugins;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace Agent.Backend.Agents;

/// <summary>
/// Safety Agent - Validates proposals for safety before execution.
/// This agent reviews T-SQL code, checks risk levels, and ensures rollback SQL is correct.
/// </summary>
public class SafetyAgent
{
    private readonly Kernel _kernel;
    private readonly ProposalPlugin _proposalPlugin;
    private readonly OpenAIOptions _openAIOptions;
    private readonly ILogger<SafetyAgent> _logger;

    public SafetyAgent(
        ProposalPlugin proposalPlugin,
        IOptions<OpenAIOptions> openAIOptions,
        ILogger<SafetyAgent> logger)
    {
        _proposalPlugin = proposalPlugin;
        _openAIOptions = openAIOptions.Value;
        _logger = logger;

        // Create Semantic Kernel with OpenAI
        var builder = Kernel.CreateBuilder()
            .AddOpenAIChatCompletion(
                modelId: _openAIOptions.ModelId,
                apiKey: _openAIOptions.ApiKey);

        _kernel = builder.Build();

        // Import proposal plugin
        _kernel.ImportPluginFromObject(_proposalPlugin, "proposals");

        _logger.LogInformation("Safety Agent initialized with model {ModelId}", _openAIOptions.ModelId);
    }

    /// <summary>
    /// Validates a proposal for safety and correctness.
    /// </summary>
    public async Task<SafetyValidationResult> ValidateProposalAsync(
        int proposalId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Safety Agent validating proposal {ProposalId}", proposalId);

            await _proposalPlugin.RecordThoughtAsync(
                "Safety",
                "observation",
                $"Starting safety validation for proposal #{proposalId}",
                proposalId);

            var prompt = $@"
You are a SQL Server safety expert responsible for validating database change proposals before execution.

Your task:
1. Use proposals-get_proposal_by_id (proposalId={proposalId}) to get the proposal details
2. Analyze the T-SQL code for:
   - Syntax correctness
   - Potential performance impact during execution
   - Risk of data loss or corruption
   - Blocking/locking concerns
   - Index creation options (ONLINE if Enterprise Edition)
3. Verify the rollback SQL:
   - Is it correct and complete?
   - Will it truly undo the change?
   - Are there any side effects?
4. Assess the risk level:
   - LOW: Safe operations like CREATE INDEX, UPDATE STATISTICS
   - MEDIUM: Operations with moderate impact like partitioning
   - HIGH: Risky operations like dropping constraints, schema changes
5. Check for common mistakes:
   - Missing ONLINE keyword for index creation in production
   - No WITH (DROP_EXISTING) for existing indexes
   - Incorrect object names or schema
6. Record your validation thoughts using proposals-record_thought (agentName='Safety', thoughtType='validation', proposalId={proposalId})

Respond with:
- APPROVED or REJECTED
- Risk assessment (confirm or suggest changes)
- Detailed reasoning
- Any concerns or recommendations
- Suggested improvements (if any)
";

            var executionSettings = new OpenAIPromptExecutionSettings
            {
                MaxTokens = _openAIOptions.MaxTokens,
                Temperature = 0.3, // Lower temperature for safety checks
                ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions
            };

            var result = await _kernel.InvokePromptAsync(
                prompt,
                new KernelArguments(executionSettings));

            var response = result.ToString();

            // Determine approval status
            var isApproved = response.Contains("APPROVED", StringComparison.OrdinalIgnoreCase) &&
                           !response.Contains("REJECTED", StringComparison.OrdinalIgnoreCase);

            // Record validation result
            var validationThought = isApproved
                ? $"? Safety validation PASSED: Proposal is safe to execute"
                : $"? Safety validation FAILED: Proposal has safety concerns";

            await _proposalPlugin.RecordThoughtAsync(
                "Safety",
                "validation",
                validationThought,
                proposalId);

            _logger.LogInformation(
                "Safety Agent validation complete for proposal {ProposalId}: {Result}",
                proposalId,
                isApproved ? "APPROVED" : "REJECTED");

            return new SafetyValidationResult
            {
                ProposalId = proposalId,
                IsApproved = isApproved,
                ValidationReport = response,
                Concerns = ExtractConcerns(response),
                Recommendations = ExtractRecommendations(response)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating proposal {ProposalId}", proposalId);

            await _proposalPlugin.RecordThoughtAsync(
                "Safety",
                "validation",
                $"? Validation error: {ex.Message}",
                proposalId);

            return new SafetyValidationResult
            {
                ProposalId = proposalId,
                IsApproved = false,
                ErrorMessage = ex.Message
            };
        }
    }

    /// <summary>
    /// Validates multiple pending proposals in batch.
    /// </summary>
    public async Task<BatchValidationResult> ValidatePendingProposalsAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Safety Agent validating all pending proposals");

            await _proposalPlugin.RecordThoughtAsync(
                "Safety",
                "observation",
                "Starting batch validation of all pending proposals");

            var prompt = @"
You are a SQL Server safety expert. Validate all pending proposals.

Your task:
1. Use proposals-get_pending_proposals to get all pending proposals
2. For each proposal:
   a. Analyze the T-SQL code for safety
   b. Verify the rollback SQL
   c. Assess risk level
   d. Record validation thoughts using proposals-record_thought
3. Summarize:
   - Total proposals reviewed
   - Number approved
   - Number with concerns
   - Critical issues found

Respond with a summary of the batch validation.
";

            var executionSettings = new OpenAIPromptExecutionSettings
            {
                MaxTokens = _openAIOptions.MaxTokens,
                Temperature = 0.3,
                ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions
            };

            var result = await _kernel.InvokePromptAsync(
                prompt,
                new KernelArguments(executionSettings));

            var response = result.ToString();

            _logger.LogInformation("Safety Agent batch validation complete");

            return new BatchValidationResult
            {
                Success = true,
                Summary = response
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in batch validation");

            return new BatchValidationResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    /// <summary>
    /// Performs a security audit on a proposal's T-SQL code.
    /// </summary>
    public async Task<SecurityAuditResult> AuditProposalSecurityAsync(
        int proposalId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Safety Agent performing security audit on proposal {ProposalId}", proposalId);

            var prompt = $@"
You are a database security expert. Audit the security implications of this proposal.

Your task:
1. Use proposals-get_proposal_by_id (proposalId={proposalId}) to get the proposal
2. Check for:
   - SQL injection vulnerabilities
   - Privilege escalation risks
   - Data exposure concerns
   - Compliance violations (GDPR, SOC 2, HIPAA)
   - Audit trail completeness
3. Record your audit findings using proposals-record_thought
4. Provide security recommendations

Respond with a detailed security audit report.
";

            var executionSettings = new OpenAIPromptExecutionSettings
            {
                MaxTokens = _openAIOptions.MaxTokens,
                Temperature = 0.2, // Very low for security
                ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions
            };

            var result = await _kernel.InvokePromptAsync(
                prompt,
                new KernelArguments(executionSettings));

            var response = result.ToString();

            _logger.LogInformation("Security audit complete for proposal {ProposalId}", proposalId);

            return new SecurityAuditResult
            {
                ProposalId = proposalId,
                AuditReport = response,
                HasSecurityConcerns = response.Contains("concern", StringComparison.OrdinalIgnoreCase) ||
                                    response.Contains("risk", StringComparison.OrdinalIgnoreCase)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error auditing proposal {ProposalId}", proposalId);

            return new SecurityAuditResult
            {
                ProposalId = proposalId,
                ErrorMessage = ex.Message
            };
        }
    }

    private static List<string> ExtractConcerns(string response)
    {
        var concerns = new List<string>();

        // Simple extraction - look for common concern indicators
        var lines = response.Split('\n');
        foreach (var line in lines)
        {
            if (line.Contains("concern", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("warning", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("risk", StringComparison.OrdinalIgnoreCase))
            {
                concerns.Add(line.Trim());
            }
        }

        return concerns;
    }

    private static List<string> ExtractRecommendations(string response)
    {
        var recommendations = new List<string>();

        var lines = response.Split('\n');
        foreach (var line in lines)
        {
            if (line.Contains("recommend", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("suggest", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("should", StringComparison.OrdinalIgnoreCase))
            {
                recommendations.Add(line.Trim());
            }
        }

        return recommendations;
    }
}

/// <summary>
/// Result of safety validation.
/// </summary>
public class SafetyValidationResult
{
    public int ProposalId { get; set; }
    public bool IsApproved { get; set; }
    public string? ValidationReport { get; set; }
    public List<string> Concerns { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Result of batch validation.
/// </summary>
public class BatchValidationResult
{
    public bool Success { get; set; }
    public string? Summary { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Result of security audit.
/// </summary>
public class SecurityAuditResult
{
    public int ProposalId { get; set; }
    public string? AuditReport { get; set; }
    public bool HasSecurityConcerns { get; set; }
    public string? ErrorMessage { get; set; }
}
