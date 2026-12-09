using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGManagement.Application.DTOs.Tenants;
using PGManagement.Application.Services;
using PGManagement.Domain.Enums;

namespace PGManagement.App.Server.Controllers;

[ApiController]
[Authorize(Policy = "RequireOwner")]
[Route("api/v1/[controller]")]
public sealed class TenantsController(ITenantService tenantService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TenantSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TenantSummaryDto>>> GetAll(
        [FromQuery] Guid? propertyId,
        [FromQuery] TenantStatus? status,
        CancellationToken cancellationToken)
    {
        return Ok(await tenantService.GetAllAsync(propertyId, status, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<TenantDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TenantDetailDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await tenantService.GetByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<TenantDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TenantDetailDto>> Create(
        [FromBody] CreateTenantRequest request,
        CancellationToken cancellationToken)
    {
        var created = await tenantService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<TenantDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TenantDetailDto>> Update(
        Guid id,
        [FromBody] UpdateTenantRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await tenantService.UpdateAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:guid}/vacate")]
    [ProducesResponseType<TenantDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TenantDetailDto>> Vacate(
        Guid id,
        [FromBody] VacateTenantRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await tenantService.VacateAsync(id, request, cancellationToken));
    }
}
