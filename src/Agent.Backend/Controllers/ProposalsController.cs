using Agent.Backend.DTOs;
using Agent.Backend.Models;
using Agent.Backend.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace Agent.Backend.Controllers;

/// <summary>
/// Controller for managing optimization proposals.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ProposalsController : ControllerBase
{
    private readonly IPendingActionsRepository _proposalRepository;
    private readonly IAgentThoughtsRepository _thoughtsRepository;
    private readonly IAuditLogRepository _auditRepository;
    private readonly ILogger<ProposalsController> _logger;

    public ProposalsController(
        IPendingActionsRepository proposalRepository,
        IAgentThoughtsRepository thoughtsRepository,
        IAuditLogRepository auditRepository,
        ILogger<ProposalsController> logger)
    {
        _proposalRepository = proposalRepository;
        _thoughtsRepository = thoughtsRepository;
        _auditRepository = auditRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get all proposals with optional filtering.
    /// </summary>
    /// <param name="status">Filter by status (pending, approved, rejected, executed, rolled_back)</param>
    /// <param name="riskLevel">Filter by risk level (LOW, MEDIUM, HIGH)</param>
    /// <param name="limit">Maximum number of results (default: 50)</param>
    [HttpGet]
    [ProducesResponseType(typeof(ProposalListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status = null,
        [FromQuery] string? riskLevel = null,
        [FromQuery] int limit = 50)
    {
        try
        {
            var proposals = await _proposalRepository.GetAllAsync(status, riskLevel, limit);
            var total = await _proposalRepository.GetCountAsync(status);

            var response = new ProposalListResponse
            {
                Proposals = proposals.Select(MapToDto).ToList(),
                Total = total,
                PageSize = limit
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving proposals");
            return StatusCode(500, new ErrorResponse
            {
                Error = new ErrorDetail
                {
                    Code = ErrorCodes.DatabaseError,
                    Message = "Failed to retrieve proposals",
                    Path = Request.Path
                }
            });
        }
    }

    /// <summary>
    /// Get all pending proposals awaiting approval.
    /// </summary>
    [HttpGet("pending")]
    [ProducesResponseType(typeof(ProposalListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPending()
    {
        try
        {
            var proposals = await _proposalRepository.GetPendingAsync();

            var response = new ProposalListResponse
            {
                Proposals = proposals.Select(MapToDto).ToList(),
                Total = proposals.Count()
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving pending proposals");
            return StatusCode(500, new ErrorResponse
            {
                Error = new ErrorDetail
                {
                    Code = ErrorCodes.DatabaseError,
                    Message = "Failed to retrieve pending proposals",
                    Path = Request.Path
                }
            });
        }
    }

    /// <summary>
    /// Get a specific proposal by ID.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ProposalDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var proposal = await _proposalRepository.GetByIdAsync(id);

            if (proposal == null)
            {
                return NotFound(new ErrorResponse
                {
                    Error = new ErrorDetail
                    {
                        Code = ErrorCodes.ProposalNotFound,
                        Message = $"Proposal with ID {id} not found",
                        Path = Request.Path
                    }
                });
            }

            return Ok(MapToDto(proposal));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving proposal {ProposalId}", id);
            return StatusCode(500, new ErrorResponse
            {
                Error = new ErrorDetail
                {
                    Code = ErrorCodes.DatabaseError,
                    Message = "Failed to retrieve proposal",
                    Path = Request.Path
                }
            });
        }
    }

    /// <summary>
    /// Approve a proposal for execution.
    /// </summary>
    [HttpPost("{id}/approve")]
    [ProducesResponseType(typeof(ProposalActionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Approve(int id, [FromBody] ApproveProposalRequest request)
    {
        try
        {
            var proposal = await _proposalRepository.GetByIdAsync(id);

            if (proposal == null)
            {
                return NotFound(new ErrorResponse
                {
                    Error = new ErrorDetail
                    {
                        Code = ErrorCodes.ProposalNotFound,
                        Message = $"Proposal with ID {id} not found",
                        Path = Request.Path
                    }
                });
            }

            if (proposal.Status != ProposalStatus.Pending)
            {
                return BadRequest(new ErrorResponse
                {
                    Error = new ErrorDetail
                    {
                        Code = ErrorCodes.InvalidStatusTransition,
                        Message = $"Proposal is in '{proposal.Status}' status and cannot be approved",
                        Path = Request.Path
                    }
                });
            }

            var success = await _proposalRepository.MarkApprovedAsync(id, request.ApproverName, request.Comments);

            if (!success)
            {
                return BadRequest(new ErrorResponse
                {
                    Error = new ErrorDetail
                    {
                        Code = ErrorCodes.InvalidStatusTransition,
                        Message = "Failed to approve proposal",
                        Path = Request.Path
                    }
                });
            }

            // Create audit log
            await _auditRepository.CreateAsync(new AuditLog
            {
                EntityType = AuditEntityType.PendingAction,
                EntityId = id,
                Action = AuditAction.Approved,
                PerformedBy = request.ApproverName,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers.UserAgent.ToString()
            });

            _logger.LogInformation(
                "Proposal {ProposalId} approved by {Approver}",
                id,
                request.ApproverName);

            return Ok(new ProposalActionResponse
            {
                Id = id,
                Status = ProposalStatus.Approved,
                ActionBy = request.ApproverName,
                ActionAt = DateTime.UtcNow,
                Message = "Proposal approved successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving proposal {ProposalId}", id);
            return StatusCode(500, new ErrorResponse
            {
                Error = new ErrorDetail
                {
                    Code = ErrorCodes.DatabaseError,
                    Message = "Failed to approve proposal",
                    Path = Request.Path
                }
            });
        }
    }

    /// <summary>
    /// Reject a proposal.
    /// </summary>
    [HttpPost("{id}/reject")]
    [ProducesResponseType(typeof(ProposalActionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Reject(int id, [FromBody] RejectProposalRequest request)
    {
        try
        {
            var proposal = await _proposalRepository.GetByIdAsync(id);

            if (proposal == null)
            {
                return NotFound(new ErrorResponse
                {
                    Error = new ErrorDetail
                    {
                        Code = ErrorCodes.ProposalNotFound,
                        Message = $"Proposal with ID {id} not found",
                        Path = Request.Path
                    }
                });
            }

            if (proposal.Status != ProposalStatus.Pending)
            {
                return BadRequest(new ErrorResponse
                {
                    Error = new ErrorDetail
                    {
                        Code = ErrorCodes.InvalidStatusTransition,
                        Message = $"Proposal is in '{proposal.Status}' status and cannot be rejected",
                        Path = Request.Path
                    }
                });
            }

            var success = await _proposalRepository.MarkRejectedAsync(id, request.RejectorName, request.Reason);

            if (!success)
            {
                return BadRequest(new ErrorResponse
                {
                    Error = new ErrorDetail
                    {
                        Code = ErrorCodes.InvalidStatusTransition,
                        Message = "Failed to reject proposal",
                        Path = Request.Path
                    }
                });
            }

            // Create audit log
            await _auditRepository.CreateAsync(new AuditLog
            {
                EntityType = AuditEntityType.PendingAction,
                EntityId = id,
                Action = AuditAction.Rejected,
                PerformedBy = request.RejectorName,
                NewValue = request.Reason,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers.UserAgent.ToString()
            });

            _logger.LogInformation(
                "Proposal {ProposalId} rejected by {Rejector}: {Reason}",
                id,
                request.RejectorName,
                request.Reason);

            return Ok(new ProposalActionResponse
            {
                Id = id,
                Status = ProposalStatus.Rejected,
                ActionBy = request.RejectorName,
                ActionAt = DateTime.UtcNow,
                Message = "Proposal rejected successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rejecting proposal {ProposalId}", id);
            return StatusCode(500, new ErrorResponse
            {
                Error = new ErrorDetail
                {
                    Code = ErrorCodes.DatabaseError,
                    Message = "Failed to reject proposal",
                    Path = Request.Path
                }
            });
        }
    }

    /// <summary>
    /// Get agent thoughts related to a proposal.
    /// </summary>
    [HttpGet("{id}/thoughts")]
    [ProducesResponseType(typeof(IEnumerable<AgentThought>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetThoughts(int id)
    {
        try
        {
            var thoughts = await _thoughtsRepository.GetByProposalIdAsync(id);
            return Ok(thoughts);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving thoughts for proposal {ProposalId}", id);
            return StatusCode(500, new ErrorResponse
            {
                Error = new ErrorDetail
                {
                    Code = ErrorCodes.DatabaseError,
                    Message = "Failed to retrieve agent thoughts",
                    Path = Request.Path
                }
            });
        }
    }

    private static ProposalDto MapToDto(PendingAction proposal)
    {
        return new ProposalDto
        {
            Id = proposal.Id,
            TsqlCode = proposal.TsqlCode,
            Reasoning = proposal.Reasoning,
            RollbackSql = proposal.RollbackSql,
            RiskLevel = proposal.RiskLevel,
            Status = proposal.Status,
            EstimatedImpact = proposal.EstimatedImpact,
            TargetQuery = proposal.TargetQuery,
            CreatedAt = proposal.CreatedAt,
            CreatedBy = proposal.CreatedBy,
            ApprovedBy = proposal.ApprovedBy,
            ApprovedAt = proposal.ApprovedAt
        };
    }
}
