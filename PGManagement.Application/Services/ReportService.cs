using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Extensions;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Application.DTOs.Dashboard;
using PGManagement.Domain.Constants;
using PGManagement.Domain.Enums;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services;

public sealed class ReportService(
    IApplicationDbContext dbContext,
    ICurrentTenantService currentTenantService,
    IFeatureEntitlementService entitlementService,
    IAuditLogService auditLogService) : IReportService
{
    public async Task<IReadOnlyList<MonthlyFinancialPointDto>> GetMonthlyOverviewAsync(
        int year,
        Guid? propertyId = null,
        CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureFeatureAsync(FeatureKeys.ReportsAdvancedFinancial, cancellationToken);
        await ValidatePropertyScopeAsync(propertyId, cancellationToken);

        var rentQuery = dbContext.RentRecords
            .AsNoTracking()
            .Where(r => r.BillingYear == year);

        var paymentQuery = dbContext.RentPayments
            .AsNoTracking()
            .Where(p => p.PaymentDate.Year == year);

        var expenseQuery = dbContext.Expenses
            .AsNoTracking()
            .Where(e => e.ExpenseDate.Year == year);

        if (propertyId.HasValue)
        {
            var pid = propertyId.Value;
            rentQuery = rentQuery.Where(r => r.PropertyId == pid);
            paymentQuery = paymentQuery.Where(p => p.PropertyId == pid);
            expenseQuery = expenseQuery.Where(e => e.PropertyId == pid);
        }

        var rentRows = await rentQuery
            .Select(r => new { r.BillingMonth, r.DueAmount, r.PaidAmount })
            .ToListAsync(cancellationToken);

        var paymentRows = await paymentQuery
            .Select(p => new { p.PaymentDate.Month, p.Amount })
            .ToListAsync(cancellationToken);

        var expenseRows = await expenseQuery
            .Select(e => new { e.ExpenseDate.Month, e.Amount })
            .ToListAsync(cancellationToken);

        var points = new List<MonthlyFinancialPointDto>(12);
        for (var month = 1; month <= 12; month++)
        {
            var billed = rentRows.Where(r => r.BillingMonth == month).Sum(r => r.DueAmount);
            var pending = rentRows.Where(r => r.BillingMonth == month).Sum(r => Math.Max(0m, r.DueAmount - r.PaidAmount));
            var collected = paymentRows.Where(p => p.Month == month).Sum(p => p.Amount);
            var expenses = expenseRows.Where(e => e.Month == month).Sum(e => e.Amount);

            points.Add(new MonthlyFinancialPointDto(
                year,
                month,
                billed,
                collected,
                pending,
                expenses,
                collected - expenses));
        }

        return points;
    }

    public async Task<IReadOnlyList<PropertyOccupancyReportDto>> GetOccupancyReportAsync(
        Guid? propertyId = null,
        CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureFeatureAsync(FeatureKeys.ReportsStandard, cancellationToken);
        await ValidatePropertyScopeAsync(propertyId, cancellationToken);

        var query = dbContext.Properties
            .AsNoTracking()
            .AsQueryable();

        if (propertyId.HasValue)
        {
            query = query.Where(p => p.Id == propertyId.Value);
        }

        var raw = await query
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Name,
                TotalRooms = p.Rooms.Count,
                TotalBeds = p.Rooms.SelectMany(r => r.Beds).Count(),
                OccupiedBeds = p.Rooms.SelectMany(r => r.Beds).Count(b => b.Status == BedStatus.Occupied),
                VacantBeds = p.Rooms.SelectMany(r => r.Beds).Count(b => b.Status == BedStatus.Vacant)
            })
            .ToListAsync(cancellationToken);

        return raw.Select(p => new PropertyOccupancyReportDto(
            p.Id,
            p.Name,
            p.TotalRooms,
            p.TotalBeds,
            p.OccupiedBeds,
            p.VacantBeds,
            p.TotalBeds == 0 ? 0m : Math.Round(p.OccupiedBeds * 100m / p.TotalBeds, 1)))
            .ToList();
    }

    public async Task<IReadOnlyList<PendingRentItemDto>> GetPendingRentAsync(
        Guid? propertyId = null,
        CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureFeatureAsync(FeatureKeys.ReportsStandard, cancellationToken);
        await ValidatePropertyScopeAsync(propertyId, cancellationToken);

        var query = dbContext.RentRecords
            .AsNoTracking()
            .Where(r => r.DueAmount > r.PaidAmount);

        if (propertyId.HasValue)
        {
            query = query.Where(r => r.PropertyId == propertyId.Value);
        }

        return await query
            .OrderBy(r => r.DueDate)
            .Select(r => new PendingRentItemDto(
                r.Id,
                r.TenantId,
                r.Tenant.FullName,
                r.Tenant.MobileNumber,
                r.Property.Name,
                r.Tenant.Room != null ? r.Tenant.Room.RoomNumber : null,
                r.BillingYear,
                r.BillingMonth,
                r.DueAmount,
                r.PaidAmount,
                r.DueAmount - r.PaidAmount,
                r.DueDate,
                r.Status.ToString()))
            .ToListAsync(cancellationToken);
    }

    public async Task<object> ExportOrganizationDataAsync(CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureFeatureAsync(FeatureKeys.CoreBasicSettings, cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var properties = await dbContext.Properties.AsNoTracking().ToListAsync(cancellationToken);
        var rooms = await dbContext.Rooms.AsNoTracking().ToListAsync(cancellationToken);
        var tenants = await dbContext.Tenants.AsNoTracking().ToListAsync(cancellationToken);
        var rentRecords = await dbContext.RentRecords.AsNoTracking().ToListAsync(cancellationToken);
        var rentPayments = await dbContext.RentPayments.AsNoTracking().ToListAsync(cancellationToken);
        var expenses = await dbContext.Expenses.AsNoTracking().ToListAsync(cancellationToken);

        await auditLogService.LogAsync(
            orgId,
            userId,
            "OrganizationDataExported",
            "Organization",
            orgId,
            cancellationToken: cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new
        {
            exportedAtUtc = DateTime.UtcNow,
            organizationId = orgId,
            properties,
            rooms,
            tenants,
            rentRecords,
            rentPayments,
            expenses
        };
    }

    private async Task ValidatePropertyScopeAsync(Guid? propertyId, CancellationToken cancellationToken)
    {
        if (propertyId.HasValue)
        {
            var exists = await dbContext.Properties
                .AnyAsync(p => p.Id == propertyId.Value, cancellationToken);

            if (!exists)
            {
                throw new NotFoundException("Selected property was not found.");
            }
            return;
        }

        var propertyCount = await dbContext.Properties.CountAsync(cancellationToken);
        if (propertyCount > 1)
        {
            await entitlementService.EnsureFeatureAsync(FeatureKeys.CombinedBusinessReports, cancellationToken);
        }
    }
}
