using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Extensions;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Application.DTOs.Tenants;
using PGManagement.Application.Services.Helpers;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Enums;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services;

public sealed class TenantService(
    IApplicationDbContext dbContext,
    ICurrentTenantService currentTenantService,
    IFeatureEntitlementService entitlementService,
    IAuditLogService auditLogService) : ITenantService
{
    public async Task<IReadOnlyList<TenantSummaryDto>> GetAllAsync(
        Guid? propertyId = null,
        TenantStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Tenants
            .AsNoTracking()
            .AsQueryable();

        if (propertyId.HasValue)
        {
            query = query.Where(t => t.PropertyId == propertyId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        return await query
            .OrderBy(t => t.Status)
            .ThenBy(t => t.FullName)
            .Select(t => new TenantSummaryDto(
                t.Id,
                t.PropertyId,
                t.Property.Name,
                t.RoomId,
                t.Room != null ? t.Room.RoomNumber : null,
                t.BedId,
                t.Bed != null ? t.Bed.BedLabel : null,
                t.FullName,
                t.MobileNumber,
                t.JoiningDate,
                t.VacatingDate,
                t.MonthlyRent,
                t.SecurityDeposit,
                t.Status.ToString()))
            .ToListAsync(cancellationToken);
    }

    public async Task<TenantDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tenant = await dbContext.Tenants
            .AsNoTracking()
            .Include(t => t.Property)
            .Include(t => t.Room)
            .Include(t => t.Bed)
            .Include(t => t.Documents)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tenant not found.");

        return MapToDetailDto(tenant);
    }

    public async Task<TenantDetailDto> CreateAsync(
        CreateTenantRequest request,
        CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureWritableSubscriptionAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var propertyExists = await dbContext.Properties
            .AnyAsync(p => p.Id == request.PropertyId, cancellationToken);

        if (!propertyExists)
        {
            throw new NotFoundException("Property not found.");
        }

        await BedAllocationHelper.AllocateVacantBedAsync(
            dbContext,
            request.PropertyId,
            request.RoomId,
            request.BedId,
            cancellationToken);

        var tenant = new Tenant
        {
            OrganizationId = orgId,
            PropertyId = request.PropertyId,
            RoomId = request.RoomId,
            BedId = request.BedId,
            FullName = request.FullName.Trim(),
            MobileNumber = request.MobileNumber.Trim(),
            Email = request.Email?.Trim().ToLowerInvariant(),
            DateOfBirth = request.DateOfBirth,
            CurrentAddress = request.CurrentAddress?.Trim(),
            PermanentAddress = request.PermanentAddress?.Trim(),
            City = request.City?.Trim(),
            State = request.State?.Trim(),
            PinCode = request.PinCode?.Trim(),
            EmergencyContactName = request.EmergencyContactName?.Trim(),
            EmergencyContactRelationship = request.EmergencyContactRelationship?.Trim(),
            EmergencyContactNumber = request.EmergencyContactNumber?.Trim(),
            JoiningDate = request.JoiningDate,
            MonthlyRent = request.MonthlyRent,
            SecurityDeposit = request.SecurityDeposit,
            Status = TenantStatus.Active
        };

        dbContext.Tenants.Add(tenant);

        await auditLogService.LogAsync(
            orgId,
            userId,
            "TenantCreated",
            nameof(Tenant),
            tenant.Id,
            new { tenant.FullName, tenant.PropertyId, tenant.RoomId, tenant.BedId },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(tenant.Id, cancellationToken);
    }

    public async Task<TenantDetailDto> UpdateAsync(
        Guid id,
        UpdateTenantRequest request,
        CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureWritableSubscriptionAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var tenant = await dbContext.Tenants
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tenant not found.");

        if (tenant.Status == TenantStatus.Vacated)
        {
            throw new ConflictException("Vacated tenant records are archived and cannot be edited.");
        }

        if (request.Status == TenantStatus.Vacated)
        {
            throw new BadRequestException("Use the vacate endpoint to vacate a tenant and release their bed.");
        }

        if (request.RoomId.HasValue && request.BedId.HasValue && request.BedId != tenant.BedId)
        {
            await BedAllocationHelper.ReleaseBedAsync(dbContext, tenant.RoomId, tenant.BedId, cancellationToken);
            await BedAllocationHelper.AllocateVacantBedAsync(
                dbContext,
                tenant.PropertyId,
                request.RoomId.Value,
                request.BedId.Value,
                cancellationToken);

            tenant.RoomId = request.RoomId.Value;
            tenant.BedId = request.BedId.Value;
        }

        tenant.FullName = request.FullName.Trim();
        tenant.MobileNumber = request.MobileNumber.Trim();
        tenant.Email = request.Email?.Trim().ToLowerInvariant();
        tenant.DateOfBirth = request.DateOfBirth;
        tenant.CurrentAddress = request.CurrentAddress?.Trim();
        tenant.PermanentAddress = request.PermanentAddress?.Trim();
        tenant.City = request.City?.Trim();
        tenant.State = request.State?.Trim();
        tenant.PinCode = request.PinCode?.Trim();
        tenant.EmergencyContactName = request.EmergencyContactName?.Trim();
        tenant.EmergencyContactRelationship = request.EmergencyContactRelationship?.Trim();
        tenant.EmergencyContactNumber = request.EmergencyContactNumber?.Trim();
        tenant.MonthlyRent = request.MonthlyRent;
        tenant.SecurityDeposit = request.SecurityDeposit;
        tenant.Status = request.Status;

        await auditLogService.LogAsync(
            orgId,
            userId,
            "TenantUpdated",
            nameof(Tenant),
            tenant.Id,
            new { tenant.FullName, Status = tenant.Status.ToString() },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(tenant.Id, cancellationToken);
    }

    public async Task<TenantDetailDto> VacateAsync(
        Guid id,
        VacateTenantRequest request,
        CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureWritableSubscriptionAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var tenant = await dbContext.Tenants
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tenant not found.");

        if (tenant.Status == TenantStatus.Vacated)
        {
            throw new ConflictException("Tenant is already vacated.");
        }

        await BedAllocationHelper.ReleaseBedAsync(dbContext, tenant.RoomId, tenant.BedId, cancellationToken);

        tenant.Status = TenantStatus.Vacated;
        tenant.VacatingDate = request.VacatingDate;

        await auditLogService.LogAsync(
            orgId,
            userId,
            "TenantVacated",
            nameof(Tenant),
            tenant.Id,
            new { tenant.FullName, request.VacatingDate },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(tenant.Id, cancellationToken);
    }

    private static TenantDetailDto MapToDetailDto(Tenant tenant)
    {
        var documents = tenant.Documents
            .OrderBy(d => d.CreatedAtUtc)
            .Select(d => new TenantDocumentDto(
                d.Id,
                d.DocumentType.ToString(),
                d.OriginalFileName,
                d.ContentType,
                d.FileSizeBytes,
                d.CreatedAtUtc))
            .ToList();

        return new TenantDetailDto(
            tenant.Id,
            tenant.PropertyId,
            tenant.Property.Name,
            tenant.RoomId,
            tenant.Room?.RoomNumber,
            tenant.BedId,
            tenant.Bed?.BedLabel,
            tenant.FullName,
            tenant.MobileNumber,
            tenant.Email,
            tenant.DateOfBirth,
            tenant.CurrentAddress,
            tenant.PermanentAddress,
            tenant.City,
            tenant.State,
            tenant.PinCode,
            tenant.EmergencyContactName,
            tenant.EmergencyContactRelationship,
            tenant.EmergencyContactNumber,
            tenant.JoiningDate,
            tenant.VacatingDate,
            tenant.MonthlyRent,
            tenant.SecurityDeposit,
            tenant.Status.ToString(),
            tenant.SourceRegistrationId,
            documents);
    }
}
