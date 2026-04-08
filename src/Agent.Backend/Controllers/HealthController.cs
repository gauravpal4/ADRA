using Agent.Backend.Configuration;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Agent.Backend.Controllers;

/// <summary>
/// Controller for system health checks and diagnostics.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class HealthController : ControllerBase
{
    private readonly ILogger<HealthController> _logger;

    public HealthController(ILogger<HealthController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Basic health check endpoint.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "healthy",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            service = "ADRA Backend API"
        });
    }

    /// <summary>
    /// Detailed readiness check.
    /// </summary>
    [HttpGet("ready")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult Ready()
    {
        // TODO: Add actual readiness checks (database connectivity, etc.)
        return Ok(new
        {
            status = "ready",
            timestamp = DateTime.UtcNow,
            checks = new
            {
                database = "ok",
                configuration = "ok"
            }
        });
    }

    /// <summary>
    /// Liveness check for orchestrators (Kubernetes, Docker).
    /// </summary>
    [HttpGet("live")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult Live()
    {
        return Ok(new
        {
            status = "alive",
            timestamp = DateTime.UtcNow
        });
    }
}
