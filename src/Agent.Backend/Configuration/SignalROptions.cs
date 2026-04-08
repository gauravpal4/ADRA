namespace Agent.Backend.Configuration;

/// <summary>
/// SignalR hub configuration options.
/// </summary>
public class SignalROptions
{
    public const string SectionName = "SignalR";

    /// <summary>
    /// Maximum buffer size for SignalR messages in bytes.
    /// </summary>
    public int MaxBufferSize { get; set; } = 32768;

    /// <summary>
    /// Keep-alive interval for SignalR connections.
    /// </summary>
    public TimeSpan KeepAliveInterval { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// Client timeout duration.
    /// </summary>
    public TimeSpan ClientTimeoutInterval { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Handshake timeout duration.
    /// </summary>
    public TimeSpan HandshakeTimeout { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// Maximum message size in bytes (default 32KB).
    /// </summary>
    public long MaximumReceiveMessageSize { get; set; } = 32 * 1024;

    /// <summary>
    /// Enable detailed error messages (disable in production).
    /// </summary>
    public bool EnableDetailedErrors { get; set; } = false;
}
