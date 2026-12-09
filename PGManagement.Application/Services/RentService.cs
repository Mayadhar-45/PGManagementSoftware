using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Extensions;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Application.DTOs.Rent;
using PGManagement.Domain.Constants;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Enums;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services;

public sealed class RentService(
    IApplicationDbContext dbContext,
    ICurrentTenantService currentTenantService,
    IFeatureEntitlementService entitlementService,
    IAuditLogService auditLogService) : IRentService
{
    public async Task<GenerateMonthlyRentResponse> GenerateMonthlyRentAsync(
        GenerateMonthlyRentRequest request,
        CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureFeatureAsync(FeatureKeys.RentAutoGenerate, cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var tenantsQuery = dbContext.Tenants
            .Include(t => t.Property)
            .Where(t => t.Status == TenantStatus.Active || t.Status == TenantStatus.NoticePeriod);

        if (request.PropertyId.HasValue)
        {
            var propertyExists = await dbContext.Properties
                .AnyAsync(p => p.Id == request.PropertyId.Value, cancellationToken);

            if (!propertyExists)
            {
                throw new NotFoundException("Property not found.");
            }

            tenantsQuery = tenantsQuery.Where(t => t.PropertyId == request.PropertyId.Value);
        }

        var tenants = await tenantsQuery.ToListAsync(cancellationToken);
        var existingTenantIds = (await dbContext.RentRecords
                .Where(r => r.BillingYear == request.BillingYear && r.BillingMonth == request.BillingMonth)
                .Select(r => r.TenantId)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var generatedCount = 0;

        foreach (var tenant in tenants)
        {
            if (existingTenantIds.Contains(tenant.Id))
            {
                continue;
            }

            var dueDate = ComputeDueDate(request.BillingYear, request.BillingMonth, tenant.Property.DefaultRentDueDay);
            var status = dueDate < today ? RentPaymentStatus.Overdue : RentPaymentStatus.Pending;

            dbContext.RentRecords.Add(new RentRecord
            {
                OrganizationId = orgId,
                PropertyId = tenant.PropertyId,
                TenantId = tenant.Id,
                BillingYear = request.BillingYear,
                BillingMonth = request.BillingMonth,
                DueAmount = tenant.MonthlyRent,
                PaidAmount = 0m,
                DueDate = dueDate,
                Status = status
            });
            generatedCount++;
        }

        await auditLogService.LogAsync(
            orgId,
            userId,
            "MonthlyRentGenerated",
            nameof(RentRecord),
            null,
            new { request.BillingYear, request.BillingMonth, generatedCount },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new GenerateMonthlyRentResponse(generatedCount, tenants.Count - generatedCount);
    }

    public async Task<RentPaymentDto> RecordPaymentAsync(
        RecordRentPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureWritableSubscriptionAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var tenant = await dbContext.Tenants
            .Include(t => t.Property)
            .FirstOrDefaultAsync(t => t.Id == request.TenantId, cancellationToken)
            ?? throw new NotFoundException("Tenant not found.");

        var record = await dbContext.RentRecords
            .FirstOrDefaultAsync(r =>
                r.TenantId == tenant.Id
                && r.BillingYear == request.BillingYear
                && r.BillingMonth == request.BillingMonth, cancellationToken);

        if (record is null)
        {
            var dueDate = ComputeDueDate(request.BillingYear, request.BillingMonth, tenant.Property.DefaultRentDueDay);
            record = new RentRecord
            {
                OrganizationId = orgId,
                PropertyId = tenant.PropertyId,
                TenantId = tenant.Id,
                BillingYear = request.BillingYear,
                BillingMonth = request.BillingMonth,
                DueAmount = tenant.MonthlyRent,
                PaidAmount = 0m,
                DueDate = dueDate,
                Status = RentPaymentStatus.Pending
            };
            dbContext.RentRecords.Add(record);
        }

        var remaining = record.DueAmount - record.PaidAmount;
        if (remaining <= 0)
        {
            throw new ConflictException("Rent for this month is already fully paid.");
        }

        if (request.Amount > remaining)
        {
            throw new BadRequestException(
                $"Payment amount ({request.Amount:0.##}) exceeds remaining balance ({remaining:0.##}).");
        }

        if (request.Amount < remaining)
        {
            await entitlementService.EnsureFeatureAsync(FeatureKeys.RentPartialPayments, cancellationToken);
        }

        var payment = new RentPayment
        {
            OrganizationId = orgId,
            PropertyId = tenant.PropertyId,
            TenantId = tenant.Id,
            RentRecordId = record.Id,
            Amount = request.Amount,
            PaymentDate = request.PaymentDate,
            PaymentMethod = request.PaymentMethod,
            ReferenceNumber = request.ReferenceNumber?.Trim(),
            Notes = request.Notes?.Trim(),
            RecordedByUserId = userId
        };

        dbContext.RentPayments.Add(payment);

        record.PaidAmount += request.Amount;
        record.Status = record.PaidAmount >= record.DueAmount
            ? RentPaymentStatus.Paid
            : RentPaymentStatus.Partial;

        await auditLogService.LogAsync(
            orgId,
            userId,
            "RentPaymentRecorded",
            nameof(RentPayment),
            payment.Id,
            new { tenant.Id, request.BillingYear, request.BillingMonth, request.Amount },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new RentPaymentDto(
            payment.Id,
            record.Id,
            tenant.Id,
            tenant.FullName,
            tenant.PropertyId,
            tenant.Property.Name,
            record.BillingYear,
            record.BillingMonth,
            payment.Amount,
            payment.PaymentDate,
            payment.PaymentMethod.ToString(),
            payment.ReferenceNumber,
            payment.Notes,
            payment.CreatedAtUtc);
    }

    public async Task<IReadOnlyList<RentRecordDto>> GetRecordsAsync(
        Guid? propertyId = null,
        int? year = null,
        int? month = null,
        RentPaymentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.RentRecords
            .AsNoTracking()
            .Include(r => r.Tenant)
                .ThenInclude(t => t.Room)
            .Include(r => r.Tenant)
                .ThenInclude(t => t.Bed)
            .Include(r => r.Property)
            .Include(r => r.Payments)
            .AsQueryable();

        if (propertyId.HasValue)
        {
            query = query.Where(r => r.PropertyId == propertyId.Value);
        }

        if (year.HasValue)
        {
            query = query.Where(r => r.BillingYear == year.Value);
        }

        if (month.HasValue)
        {
            query = query.Where(r => r.BillingMonth == month.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        var rows = await query
            .OrderByDescending(r => r.BillingYear)
            .ThenByDescending(r => r.BillingMonth)
            .ThenBy(r => r.Tenant.FullName)
            .ToListAsync(cancellationToken);

        return rows.Select(r => new RentRecordDto(
            r.Id,
            r.TenantId,
            r.Tenant.FullName,
            r.Tenant.MobileNumber,
            r.PropertyId,
            r.Property.Name,
            r.Tenant.Room?.RoomNumber,
            r.Tenant.Bed?.BedLabel,
            r.BillingYear,
            r.BillingMonth,
            r.DueAmount,
            r.PaidAmount,
            Math.Max(0m, r.DueAmount - r.PaidAmount),
            r.DueDate,
            r.Status.ToString(),
            r.Payments.OrderByDescending(p => p.PaymentDate).Select(p => (DateOnly?)p.PaymentDate).FirstOrDefault()))
            .ToList();
    }

    public async Task<IReadOnlyList<RentPaymentDto>> GetPaymentsAsync(
        Guid? propertyId = null,
        Guid? tenantId = null,
        int? year = null,
        int? month = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.RentPayments
            .AsNoTracking()
            .Include(p => p.Tenant)
            .Include(p => p.RentRecord)
                .ThenInclude(r => r.Property)
            .AsQueryable();

        if (propertyId.HasValue)
        {
            query = query.Where(p => p.PropertyId == propertyId.Value);
        }

        if (tenantId.HasValue)
        {
            query = query.Where(p => p.TenantId == tenantId.Value);
        }

        if (year.HasValue)
        {
            query = query.Where(p => p.RentRecord.BillingYear == year.Value);
        }

        if (month.HasValue)
        {
            query = query.Where(p => p.RentRecord.BillingMonth == month.Value);
        }

        return await query
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.CreatedAtUtc)
            .Select(p => new RentPaymentDto(
                p.Id,
                p.RentRecordId,
                p.TenantId,
                p.Tenant.FullName,
                p.PropertyId,
                p.RentRecord.Property.Name,
                p.RentRecord.BillingYear,
                p.RentRecord.BillingMonth,
                p.Amount,
                p.PaymentDate,
                p.PaymentMethod.ToString(),
                p.ReferenceNumber,
                p.Notes,
                p.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<RentCollectionSummaryDto> GetSummaryAsync(
        int year,
        int month,
        Guid? propertyId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.RentRecords
            .AsNoTracking()
            .Where(r => r.BillingYear == year && r.BillingMonth == month);

        if (propertyId.HasValue)
        {
            query = query.Where(r => r.PropertyId == propertyId.Value);
        }

        var rows = await query
            .Select(r => new { r.DueAmount, r.PaidAmount, r.Status })
            .ToListAsync(cancellationToken);

        var totalBilled = rows.Sum(r => r.DueAmount);
        var totalCollected = rows.Sum(r => r.PaidAmount);
        var totalPending = rows.Sum(r => Math.Max(0m, r.DueAmount - r.PaidAmount));
        var paidCount = rows.Count(r => r.Status == RentPaymentStatus.Paid);
        var pendingOrPartialCount = rows.Count(r => r.Status != RentPaymentStatus.Paid);

        return new RentCollectionSummaryDto(
            year,
            month,
            totalBilled,
            totalCollected,
            totalPending,
            paidCount,
            pendingOrPartialCount);
    }

    private static DateOnly ComputeDueDate(int year, int month, int dueDay)
    {
        var safeDay = Math.Clamp(dueDay, 1, DateTime.DaysInMonth(year, month));
        return new DateOnly(year, month, safeDay);
    }
}
