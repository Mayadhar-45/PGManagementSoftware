using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGManagement.Application.DTOs.Registrations;
using PGManagement.Application.DTOs.Tenants;
using PGManagement.Application.Services;
using PGManagement.Domain.Enums;

namespace PGManagement.App.Server.Controllers;

[ApiController]
[Authorize(Policy = "RequireOwner")]
[Route("api/v1/[controller]")]
public sealed class RegistrationsController(ITenantRegistrationService registrationService) : ControllerBase
{
    [HttpPost("links")]
    [ProducesResponseType<CreateRegistrationLinkResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CreateRegistrationLinkResponse>> CreateLink(
        [FromBody] CreateRegistrationLinkRequest request,
        CancellationToken cancellationToken)
    {
        var created = await registrationService.CreateLinkAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.RegistrationId }, created);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RegistrationSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RegistrationSummaryDto>>> GetAll(
        [FromQuery] Guid? propertyId,
        [FromQuery] RegistrationStatus? status,
        CancellationToken cancellationToken)
    {
        return Ok(await registrationService.GetAllAsync(propertyId, status, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<RegistrationDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RegistrationDetailDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await registrationService.GetByIdAsync(id, cancellationToken));
    }

    [HttpPost("{id:guid}/revoke")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken cancellationToken)
    {
        await registrationService.RevokeAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType<TenantDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TenantDetailDto>> Approve(
        Guid id,
        [FromBody] ApproveRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await registrationService.ApproveAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reject(
        Guid id,
        [FromBody] RejectRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        await registrationService.RejectAsync(id, request, cancellationToken);
        return NoContent();
    }
}
