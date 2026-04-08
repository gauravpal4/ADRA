namespace Agent.Backend.Configuration;

/// <summary>
/// OpenAI service configuration options.
/// </summary>
public class OpenAIOptions
{
    public const string SectionName = "OpenAI";

    /// <summary>
    /// The OpenAI model to use (e.g., "gpt-4-turbo", "gpt-4", "gpt-3.5-turbo").
    /// </summary>
    public required string ModelId { get; set; }

    /// <summary>
    /// OpenAI API endpoint URL.
    /// </summary>
    public required string Endpoint { get; set; }

    /// <summary>
    /// OpenAI API key (should be stored in user secrets or Key Vault).
    /// </summary>
    public required string ApiKey { get; set; }

    /// <summary>
    /// Maximum tokens for completion requests.
    /// </summary>
    public int MaxTokens { get; set; } = 4000;

    /// <summary>
    /// Temperature for response generation (0.0 to 1.0).
    /// </summary>
    public double Temperature { get; set; } = 0.7;

    /// <summary>
    /// Timeout for API requests in seconds.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;
}
