using PGManagement.Application.DTOs.Dashboard;

namespace PGManagement.Application.Services;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(
        Guid? propertyId = null,
        CancellationToken cancellationToken = default);
}

public interface IReportService
{
    Task<IReadOnlyList<MonthlyFinancialPointDto>> GetMonthlyOverviewAsync(
        int year,
        Guid? propertyId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PropertyOccupancyReportDto>> GetOccupancyReportAsync(
        Guid? propertyId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PendingRentItemDto>> GetPendingRentAsync(
        Guid? propertyId = null,
        CancellationToken cancellationToken = default);

    Task<object> ExportOrganizationDataAsync(CancellationToken cancellationToken = default);
}
