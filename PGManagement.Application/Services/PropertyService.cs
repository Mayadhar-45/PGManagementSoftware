using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Extensions;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Application.DTOs.Properties;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Enums;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services;

public sealed class PropertyService(
    IApplicationDbContext dbContext,
    ICurrentTenantService currentTenantService,
    IFeatureEntitlementService entitlementService,
    IAuditLogService auditLogService) : IPropertyService
{
    public async Task<IReadOnlyList<PropertyDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Properties
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new PropertyDto(
                p.Id,
                p.Name,
                p.PropertyType.ToString(),
                p.AddressLine1,
                p.City,
                p.State,
                p.PinCode,
                p.ContactNumber,
                p.TotalFloors,
                p.Description,
                p.DefaultRentDueDay,
                p.DefaultSecurityDeposit,
                p.IsActive,
                p.Rooms.Count,
                p.Rooms.SelectMany(r => r.Beds).Count(),
                p.Rooms.SelectMany(r => r.Beds).Count(b => b.Status == BedStatus.Occupied),
                p.Rooms.SelectMany(r => r.Beds).Count(b => b.Status == BedStatus.Vacant),
                p.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<PropertyDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var dto = await dbContext.Properties
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new PropertyDto(
                p.Id,
                p.Name,
                p.PropertyType.ToString(),
                p.AddressLine1,
                p.City,
                p.State,
                p.PinCode,
                p.ContactNumber,
                p.TotalFloors,
                p.Description,
                p.DefaultRentDueDay,
                p.DefaultSecurityDeposit,
                p.IsActive,
                p.Rooms.Count,
                p.Rooms.SelectMany(r => r.Beds).Count(),
                p.Rooms.SelectMany(r => r.Beds).Count(b => b.Status == BedStatus.Occupied),
                p.Rooms.SelectMany(r => r.Beds).Count(b => b.Status == BedStatus.Vacant),
                p.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        return dto ?? throw new NotFoundException("Property not found.");
    }

    public async Task<PropertyDto> CreateAsync(CreatePropertyRequest request, CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureCanAddPropertyAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();
        var trimmedName = request.Name.Trim();

        var nameExists = await dbContext.Properties
            .AnyAsync(p => p.Name == trimmedName, cancellationToken);

        if (nameExists)
        {
            throw new ConflictException($"A property named '{trimmedName}' already exists.");
        }

        var property = new Property
        {
            OrganizationId = orgId,
            Name = trimmedName,
            PropertyType = request.PropertyType,
            AddressLine1 = request.AddressLine1.Trim(),
            City = request.City.Trim(),
            State = request.State.Trim(),
            PinCode = string.IsNullOrWhiteSpace(request.PinCode) ? null : request.PinCode.Trim(),
            ContactNumber = request.ContactNumber.Trim(),
            TotalFloors = request.TotalFloors,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            DefaultRentDueDay = request.DefaultRentDueDay,
            DefaultSecurityDeposit = request.DefaultSecurityDeposit,
            IsActive = true
        };

        dbContext.Properties.Add(property);

        await auditLogService.LogAsync(
            orgId,
            userId,
            "PropertyCreated",
            nameof(Property),
            property.Id,
            new { property.Name, PropertyType = property.PropertyType.ToString(), property.City },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(property.Id, cancellationToken);
    }

    public async Task<PropertyDto> UpdateAsync(Guid id, UpdatePropertyRequest request, CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureWritableSubscriptionAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var property = await dbContext.Properties
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException("Property not found.");

        var trimmedName = request.Name.Trim();
        var duplicateName = await dbContext.Properties
            .AnyAsync(p => p.Id != id && p.Name == trimmedName, cancellationToken);

        if (duplicateName)
        {
            throw new ConflictException($"Another property named '{trimmedName}' already exists.");
        }

        property.Name = trimmedName;
        property.PropertyType = request.PropertyType;
        property.AddressLine1 = request.AddressLine1.Trim();
        property.City = request.City.Trim();
        property.State = request.State.Trim();
        property.PinCode = string.IsNullOrWhiteSpace(request.PinCode) ? null : request.PinCode.Trim();
        property.ContactNumber = request.ContactNumber.Trim();
        property.TotalFloors = request.TotalFloors;
        property.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        property.DefaultRentDueDay = request.DefaultRentDueDay;
        property.DefaultSecurityDeposit = request.DefaultSecurityDeposit;
        property.IsActive = request.IsActive;

        await auditLogService.LogAsync(
            orgId,
            userId,
            "PropertyUpdated",
            nameof(Property),
            property.Id,
            new { property.Name, PropertyType = property.PropertyType.ToString(), property.IsActive },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(property.Id, cancellationToken);
    }
}
