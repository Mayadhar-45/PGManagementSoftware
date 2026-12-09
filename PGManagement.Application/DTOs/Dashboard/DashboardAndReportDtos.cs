namespace PGManagement.Application.DTOs.Dashboard;

public sealed record RecentPaymentItemDto(
    Guid PaymentId,
    string TenantName,
    string PropertyName,
    decimal Amount,
    string PaymentMethod,
    DateOnly PaymentDate);

public sealed record RecentActivityItemDto(
    Guid Id,
    string Action,
    string EntityName,
    Guid? EntityId,
    DateTime CreatedAtUtc);

public sealed record DashboardSummaryDto(
    int TotalRooms,
    int TotalBeds,
    int OccupiedBeds,
    int VacantBeds,
    int TotalActiveTenants,
    int PendingRegistrations,
    decimal MonthlyRentCollected,
    decimal PendingRent,
    decimal TotalOutstandingRent,
    decimal MonthlyExpenses,
    IReadOnlyList<RecentPaymentItemDto> RecentPayments,
    IReadOnlyList<RecentActivityItemDto> RecentActivities);

public sealed record MonthlyFinancialPointDto(
    int Year,
    int Month,
    decimal RentBilled,
    decimal RentCollected,
    decimal PendingRent,
    decimal TotalExpenses,
    decimal NetIncome);

public sealed record PropertyOccupancyReportDto(
    Guid PropertyId,
    string PropertyName,
    int TotalRooms,
    int TotalBeds,
    int OccupiedBeds,
    int VacantBeds,
    decimal OccupancyRatePercent);

public sealed record PendingRentItemDto(
    Guid RentRecordId,
    Guid TenantId,
    string TenantName,
    string MobileNumber,
    string PropertyName,
    string? RoomNumber,
    int BillingYear,
    int BillingMonth,
    decimal DueAmount,
    decimal PaidAmount,
    decimal OutstandingAmount,
    DateOnly DueDate,
    string Status);
