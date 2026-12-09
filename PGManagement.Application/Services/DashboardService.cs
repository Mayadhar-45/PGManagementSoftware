using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Application.DTOs.Dashboard;
using PGManagement.Domain.Enums;

namespace PGManagement.Application.Services;

public sealed class DashboardService(IApplicationDbContext dbContext) : IDashboardService
{
    public async Task<DashboardSummaryDto> GetSummaryAsync(
        Guid? propertyId = null,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var currentYear = now.Year;
        var currentMonth = now.Month;

        var roomsQuery = dbContext.Rooms.AsNoTracking().AsQueryable();
        var bedsQuery = dbContext.Beds.AsNoTracking().AsQueryable();
        var tenantsQuery = dbContext.Tenants.AsNoTracking()
            .Where(t => t.Status == TenantStatus.Active || t.Status == TenantStatus.NoticePeriod);
        var registrationsQuery = dbContext.TenantRegistrations.AsNoTracking()
            .Where(r => r.Status == RegistrationStatus.FormSubmitted || r.Status == RegistrationStatus.PendingVerification);
        var rentRecordsQuery = dbContext.RentRecords.AsNoTracking().AsQueryable();
        var rentPaymentsQuery = dbContext.RentPayments.AsNoTracking().AsQueryable();
        var expensesQuery = dbContext.Expenses.AsNoTracking().AsQueryable();

        if (propertyId.HasValue)
        {
            var pid = propertyId.Value;
            roomsQuery = roomsQuery.Where(r => r.PropertyId == pid);
            bedsQuery = bedsQuery.Where(b => b.PropertyId == pid);
            tenantsQuery = tenantsQuery.Where(t => t.PropertyId == pid);
            registrationsQuery = registrationsQuery.Where(r => r.PropertyId == pid);
            rentRecordsQuery = rentRecordsQuery.Where(r => r.PropertyId == pid);
            rentPaymentsQuery = rentPaymentsQuery.Where(p => p.PropertyId == pid);
            expensesQuery = expensesQuery.Where(e => e.PropertyId == pid);
        }

        var totalRooms = await roomsQuery.CountAsync(cancellationToken);
        var bedStatuses = await bedsQuery.Select(b => b.Status).ToListAsync(cancellationToken);
        var totalBeds = bedStatuses.Count;
        var occupiedBeds = bedStatuses.Count(s => s == BedStatus.Occupied);
        var vacantBeds = bedStatuses.Count(s => s == BedStatus.Vacant);

        var totalActiveTenants = await tenantsQuery.CountAsync(cancellationToken);
        var pendingRegistrations = await registrationsQuery.CountAsync(cancellationToken);

        var monthlyRentCollected = await rentPaymentsQuery
            .Where(p => p.PaymentDate.Year == currentYear && p.PaymentDate.Month == currentMonth)
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;

        var rentBalances = await rentRecordsQuery
            .Select(r => new { r.BillingYear, r.BillingMonth, r.DueAmount, r.PaidAmount })
            .ToListAsync(cancellationToken);

        var currentMonthPendingRent = rentBalances
            .Where(r => r.BillingYear == currentYear && r.BillingMonth == currentMonth)
            .Sum(r => Math.Max(0m, r.DueAmount - r.PaidAmount));

        var totalOutstandingRent = rentBalances
            .Sum(r => Math.Max(0m, r.DueAmount - r.PaidAmount));

        var monthlyExpenses = await expensesQuery
            .Where(e => e.ExpenseDate.Year == currentYear && e.ExpenseDate.Month == currentMonth)
            .SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;

        var recentPayments = await rentPaymentsQuery
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.CreatedAtUtc)
            .Take(5)
            .Select(p => new RecentPaymentItemDto(
                p.Id,
                p.Tenant.FullName,
                p.RentRecord.Property.Name,
                p.Amount,
                p.PaymentMethod.ToString(),
                p.PaymentDate))
            .ToListAsync(cancellationToken);

        var recentActivities = await dbContext.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAtUtc)
            .Take(8)
            .Select(a => new RecentActivityItemDto(
                a.Id,
                a.Action,
                a.EntityName,
                a.EntityId,
                a.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new DashboardSummaryDto(
            totalRooms,
            totalBeds,
            occupiedBeds,
            vacantBeds,
            totalActiveTenants,
            pendingRegistrations,
            monthlyRentCollected,
            currentMonthPendingRent,
            totalOutstandingRent,
            monthlyExpenses,
            recentPayments,
            recentActivities);
    }
}
