using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGManagement.Application.DTOs.Rent;
using PGManagement.Application.Services;
using PGManagement.Domain.Enums;

namespace PGManagement.App.Server.Controllers;

[ApiController]
[Authorize(Policy = "RequireOwner")]
[Route("api/v1/[controller]")]
public sealed class RentController(IRentService rentService) : ControllerBase
{
    [HttpPost("generate")]
    [ProducesResponseType<GenerateMonthlyRentResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GenerateMonthlyRentResponse>> Generate(
        [FromBody] GenerateMonthlyRentRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await rentService.GenerateMonthlyRentAsync(request, cancellationToken));
    }

    [HttpPost("payments")]
    [ProducesResponseType<RentPaymentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RentPaymentDto>> RecordPayment(
        [FromBody] RecordRentPaymentRequest request,
        CancellationToken cancellationToken)
    {
        var payment = await rentService.RecordPaymentAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, payment);
    }

    [HttpGet("records")]
    [ProducesResponseType<IReadOnlyList<RentRecordDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RentRecordDto>>> GetRecords(
        [FromQuery] Guid? propertyId,
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] RentPaymentStatus? status,
        CancellationToken cancellationToken)
    {
        return Ok(await rentService.GetRecordsAsync(propertyId, year, month, status, cancellationToken));
    }

    [HttpGet("payments")]
    [ProducesResponseType<IReadOnlyList<RentPaymentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RentPaymentDto>>> GetPayments(
        [FromQuery] Guid? propertyId,
        [FromQuery] Guid? tenantId,
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken cancellationToken)
    {
        return Ok(await rentService.GetPaymentsAsync(propertyId, tenantId, year, month, cancellationToken));
    }

    [HttpGet("summary")]
    [ProducesResponseType<RentCollectionSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RentCollectionSummaryDto>> GetSummary(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] Guid? propertyId,
        CancellationToken cancellationToken)
    {
        return Ok(await rentService.GetSummaryAsync(year, month, propertyId, cancellationToken));
    }
}
