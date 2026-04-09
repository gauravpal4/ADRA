using Agent.Backend.Hubs;
using Agent.Backend.Plugins;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Agent.Backend.Controllers;

/// <summary>
/// Controller for testing agents and SignalR streaming.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class TestController : ControllerBase
{
    private readonly ProposalPlugin _proposalPlugin;
    private readonly IHubContext<ThoughtStreamHub> _hubContext;
    private readonly ILogger<TestController> _logger;

    public TestController(
        ProposalPlugin proposalPlugin,
        IHubContext<ThoughtStreamHub> hubContext,
        ILogger<TestController> logger)
    {
        _proposalPlugin = proposalPlugin;
        _hubContext = hubContext;
        _logger = logger;
    }

    /// <summary>
    /// Test broadcasting a thought through SignalR.
    /// </summary>
    [HttpPost("broadcast-thought")]
    public async Task<IActionResult> BroadcastThought()
    {
        try
        {
            _logger.LogInformation("Broadcasting test thought");

            // Record a test thought
            var result = await _proposalPlugin.RecordThoughtAsync(
                "Orchestrator",
                "observation",
                $"?? Test thought broadcast at {DateTime.UtcNow:HH:mm:ss}");

            return Ok(new
            {
                success = true,
                message = "Thought broadcasted successfully",
                result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error broadcasting test thought");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Test broadcasting an event through SignalR.
    /// </summary>
    [HttpPost("broadcast-event")]
    public async Task<IActionResult> BroadcastEvent([FromBody] TestEventRequest request)
    {
        try
        {
            _logger.LogInformation("Broadcasting test event: {EventType}", request.EventType);

            await _hubContext.BroadcastEventAsync(
                request.EventType,
                new
                {
                    message = request.Message,
                    timestamp = DateTime.UtcNow
                });

            return Ok(new
            {
                success = true,
                message = "Event broadcasted successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error broadcasting test event");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Test broadcasting a proposal status change.
    /// </summary>
    [HttpPost("broadcast-status")]
    public async Task<IActionResult> BroadcastProposalStatus([FromBody] TestStatusRequest request)
    {
        try
        {
            _logger.LogInformation(
                "Broadcasting status change for proposal {ProposalId}: {OldStatus} -> {NewStatus}",
                request.ProposalId,
                request.OldStatus,
                request.NewStatus);

            await _hubContext.BroadcastProposalStatusAsync(
                request.ProposalId,
                request.OldStatus,
                request.NewStatus,
                request.ChangedBy);

            return Ok(new
            {
                success = true,
                message = "Status change broadcasted successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error broadcasting status change");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Simulate an agent workflow with multiple thoughts.
    /// </summary>
    [HttpPost("simulate-workflow")]
    public async Task<IActionResult> SimulateWorkflow()
    {
        try
        {
            _logger.LogInformation("Simulating agent workflow with SignalR broadcasting");

            // Step 1: Orchestrator starts
            await _proposalPlugin.RecordThoughtAsync(
                "Orchestrator",
                "action",
                "?? Starting autonomous database optimization workflow");

            await Task.Delay(1000);

            // Step 2: DBA Agent observes
            await _proposalPlugin.RecordThoughtAsync(
                "DBA",
                "observation",
                "?? Monitoring detected expensive query: CPU=125000ms, Reads=5000000");

            await Task.Delay(1000);

            // Step 3: DBA Agent thinks
            await _proposalPlugin.RecordThoughtAsync(
                "DBA",
                "thought",
                "?? Missing index on CustomerId causing table scans. Table has 1M rows.");

            await Task.Delay(1000);

            // Step 4: DBA Agent creates proposal
            await _proposalPlugin.RecordThoughtAsync(
                "DBA",
                "action",
                "?? Generated proposal: CREATE INDEX IX_Orders_CustomerId with INCLUDE columns");

            await Task.Delay(1000);

            // Step 5: Safety Agent validates
            await _proposalPlugin.RecordThoughtAsync(
                "Safety",
                "validation",
                "? Proposal validated: LOW risk, non-blocking online index creation");

            await Task.Delay(1000);

            // Step 6: Orchestrator completes
            await _proposalPlugin.RecordThoughtAsync(
                "Orchestrator",
                "action",
                "? Workflow complete. Proposal awaiting human approval.");

            return Ok(new
            {
                success = true,
                message = "Workflow simulation complete - check SignalR stream for thoughts"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error simulating workflow");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}

public class TestEventRequest
{
    public required string EventType { get; set; }
    public required string Message { get; set; }
}

public class TestStatusRequest
{
    public int ProposalId { get; set; }
    public required string OldStatus { get; set; }
    public required string NewStatus { get; set; }
    public string? ChangedBy { get; set; }
}
