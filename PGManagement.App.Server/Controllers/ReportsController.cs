using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGManagement.Application.DTOs.Dashboard;
using PGManagement.Application.Services;

namespace PGManagement.App.Server.Controllers;

[ApiController]
[Authorize(Policy = "RequireOwner")]
[Route("api/v1/[controller]")]
public sealed class ReportsController(IReportService reportService) : ControllerBase
{
    [HttpGet("monthly-overview")]
    [ProducesResponseType<IReadOnlyList<MonthlyFinancialPointDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MonthlyFinancialPointDto>>> GetMonthlyOverview(
        [FromQuery] int? year,
        [FromQuery] Guid? propertyId,
        CancellationToken cancellationToken)
    {
        var targetYear = year ?? DateTime.UtcNow.Year;
        return Ok(await reportService.GetMonthlyOverviewAsync(targetYear, propertyId, cancellationToken));
    }

    [HttpGet("occupancy")]
    [ProducesResponseType<IReadOnlyList<PropertyOccupancyReportDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PropertyOccupancyReportDto>>> GetOccupancy(
        [FromQuery] Guid? propertyId,
        CancellationToken cancellationToken)
    {
        return Ok(await reportService.GetOccupancyReportAsync(propertyId, cancellationToken));
    }

    [HttpGet("pending-rent")]
    [ProducesResponseType<IReadOnlyList<PendingRentItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PendingRentItemDto>>> GetPendingRent(
        [FromQuery] Guid? propertyId,
        CancellationToken cancellationToken)
    {
        return Ok(await reportService.GetPendingRentAsync(propertyId, cancellationToken));
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportOrganizationData(CancellationToken cancellationToken)
    {
        var export = await reportService.ExportOrganizationDataAsync(cancellationToken);
        return Ok(export);
    }
}
