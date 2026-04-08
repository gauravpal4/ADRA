namespace Agent.Backend.DTOs;

/// <summary>
/// Standard API error response.
/// </summary>
public class ErrorResponse
{
    public required ErrorDetail Error { get; set; }
}

/// <summary>
/// Error detail information.
/// </summary>
public class ErrorDetail
{
    public required string Code { get; set; }
    public required string Message { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? Path { get; set; }
    public string? RequestId { get; set; }
    public Dictionary<string, string[]>? ValidationErrors { get; set; }
}

/// <summary>
/// Error codes enumeration.
/// </summary>
public static class ErrorCodes
{
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";
    public const string ProposalNotFound = "PROPOSAL_NOT_FOUND";
    public const string InvalidStatusTransition = "INVALID_STATUS_TRANSITION";
    public const string ValidationError = "VALIDATION_ERROR";
    public const string ExecutionFailed = "EXECUTION_FAILED";
    public const string OpenAIApiError = "OPENAI_API_ERROR";
    public const string DatabaseError = "DATABASE_ERROR";
    public const string RateLimitExceeded = "RATE_LIMIT_EXCEEDED";
}

/// <summary>
/// Standard success response.
/// </summary>
public class SuccessResponse<T>
{
    public required T Data { get; set; }
    public string? Message { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
