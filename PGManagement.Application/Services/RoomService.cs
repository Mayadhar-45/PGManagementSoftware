using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Extensions;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Application.DTOs.Rooms;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Enums;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services;

public sealed class RoomService(
    IApplicationDbContext dbContext,
    ICurrentTenantService currentTenantService,
    IFeatureEntitlementService entitlementService,
    IAuditLogService auditLogService) : IRoomService
{
    public async Task<IReadOnlyList<RoomDto>> GetAllAsync(
        Guid? propertyId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Rooms
            .AsNoTracking()
            .Include(r => r.Property)
            .Include(r => r.Beds)
                .ThenInclude(b => b.Tenants.Where(t => t.Status == TenantStatus.Active || t.Status == TenantStatus.NoticePeriod))
            .AsQueryable();

        if (propertyId.HasValue)
        {
            var propertyExists = await dbContext.Properties
                .AnyAsync(p => p.Id == propertyId.Value, cancellationToken);

            if (!propertyExists)
            {
                throw new NotFoundException("Property not found.");
            }

            query = query.Where(r => r.PropertyId == propertyId.Value);
        }

        var rooms = await query
            .OrderBy(r => r.Floor)
            .ThenBy(r => r.RoomNumber)
            .ToListAsync(cancellationToken);

        return rooms.Select(MapToDto).ToList();
    }

    public async Task<RoomDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var room = await dbContext.Rooms
            .AsNoTracking()
            .Include(r => r.Property)
            .Include(r => r.Beds)
                .ThenInclude(b => b.Tenants.Where(t => t.Status == TenantStatus.Active || t.Status == TenantStatus.NoticePeriod))
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Room not found.");

        return MapToDto(room);
    }

    public async Task<RoomDto> CreateAsync(CreateRoomRequest request, CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureWritableSubscriptionAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var property = await dbContext.Properties
            .FirstOrDefaultAsync(p => p.Id == request.PropertyId, cancellationToken)
            ?? throw new NotFoundException("Property not found.");

        var roomNumber = request.RoomNumber.Trim();
        var duplicateRoom = await dbContext.Rooms
            .AnyAsync(r => r.PropertyId == property.Id && r.RoomNumber == roomNumber, cancellationToken);

        if (duplicateRoom)
        {
            throw new ConflictException($"Room '{roomNumber}' already exists in '{property.Name}'.");
        }

        var room = new Room
        {
            OrganizationId = orgId,
            PropertyId = property.Id,
            RoomNumber = roomNumber,
            Floor = request.Floor.Trim(),
            TotalBeds = request.TotalBeds,
            MonthlyRentPerBed = request.MonthlyRentPerBed,
            Status = RoomStatus.Available
        };

        for (var i = 1; i <= request.TotalBeds; i++)
        {
            room.Beds.Add(new Bed
            {
                OrganizationId = orgId,
                PropertyId = property.Id,
                Room = room,
                BedLabel = $"Bed {i}",
                Status = BedStatus.Vacant
            });
        }

        dbContext.Rooms.Add(room);

        await auditLogService.LogAsync(
            orgId,
            userId,
            "RoomCreated",
            nameof(Room),
            room.Id,
            new { property.Id, room.RoomNumber, room.TotalBeds },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(room.Id, cancellationToken);
    }

    public async Task<RoomDto> UpdateAsync(Guid id, UpdateRoomRequest request, CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureWritableSubscriptionAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var room = await dbContext.Rooms
            .Include(r => r.Beds)
                .ThenInclude(b => b.Tenants)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Room not found.");

        var roomNumber = request.RoomNumber.Trim();
        var duplicateRoom = await dbContext.Rooms
            .AnyAsync(r => r.Id != id && r.PropertyId == room.PropertyId && r.RoomNumber == roomNumber, cancellationToken);

        if (duplicateRoom)
        {
            throw new ConflictException($"Room '{roomNumber}' already exists in this property.");
        }

        if (request.TotalBeds > room.Beds.Count)
        {
            AddBeds(room, orgId, request.TotalBeds - room.Beds.Count);
        }
        else if (request.TotalBeds < room.Beds.Count)
        {
            await RemoveExcessBedsAsync(room, room.Beds.Count - request.TotalBeds, cancellationToken);
        }

        room.RoomNumber = roomNumber;
        room.Floor = request.Floor.Trim();
        room.TotalBeds = room.Beds.Count;
        room.MonthlyRentPerBed = request.MonthlyRentPerBed;
        room.Status = ResolveRoomStatus(request.Status, room.Beds);

        await auditLogService.LogAsync(
            orgId,
            userId,
            "RoomUpdated",
            nameof(Room),
            room.Id,
            new { room.RoomNumber, room.TotalBeds, Status = room.Status.ToString() },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(room.Id, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureWritableSubscriptionAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var room = await dbContext.Rooms
            .Include(r => r.Beds)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Room not found.");

        var hasOccupiedOrReservedBeds = room.Beds.Any(b => b.Status is BedStatus.Occupied or BedStatus.Reserved);
        if (hasOccupiedOrReservedBeds)
        {
            throw new ConflictException("Cannot delete a room that has occupied or reserved beds.");
        }

        var hasTenantHistory = await dbContext.Tenants
            .AnyAsync(t => t.RoomId == id || (t.BedId.HasValue && room.Beds.Select(b => b.Id).Contains(t.BedId.Value)), cancellationToken);

        var hasRegistrationReferences = await dbContext.TenantRegistrations
            .AnyAsync(tr => tr.PreferredRoomId == id, cancellationToken);

        if (hasTenantHistory || hasRegistrationReferences)
        {
            throw new ConflictException("Cannot delete a room with tenant or registration history. Set its status to Maintenance instead.");
        }

        dbContext.Beds.RemoveRange(room.Beds);
        dbContext.Rooms.Remove(room);

        await auditLogService.LogAsync(
            orgId,
            userId,
            "RoomDeleted",
            nameof(Room),
            room.Id,
            new { room.RoomNumber, room.PropertyId },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private void AddBeds(Room room, Guid orgId, int countToAdd)
    {
        var existingLabels = room.Beds.Select(b => b.BedLabel).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var nextIndex = 1;

        for (var added = 0; added < countToAdd; added++)
        {
            while (existingLabels.Contains($"Bed {nextIndex}"))
            {
                nextIndex++;
            }

            var label = $"Bed {nextIndex}";
            existingLabels.Add(label);
            var bed = new Bed
            {
                OrganizationId = orgId,
                PropertyId = room.PropertyId,
                RoomId = room.Id,
                BedLabel = label,
                Status = BedStatus.Vacant
            };
            room.Beds.Add(bed);
            dbContext.Beds.Add(bed);
            nextIndex++;
        }
    }

    private async Task RemoveExcessBedsAsync(Room room, int countToRemove, CancellationToken cancellationToken)
    {
        var referencedBedIds = await dbContext.TenantRegistrations
            .Where(tr => tr.PreferredBedId.HasValue && tr.PreferredRoomId == room.Id)
            .Select(tr => tr.PreferredBedId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

        var removableBeds = room.Beds
            .Where(b => b.Status == BedStatus.Vacant && b.Tenants.Count == 0 && !referencedBedIds.Contains(b.Id))
            .OrderByDescending(b => b.BedLabel)
            .Take(countToRemove)
            .ToList();

        if (removableBeds.Count < countToRemove)
        {
            throw new ConflictException(
                "Cannot reduce beds below the count of occupied, reserved, or history-linked beds.");
        }

        foreach (var bed in removableBeds)
        {
            room.Beds.Remove(bed);
            dbContext.Beds.Remove(bed);
        }
    }

    private static RoomStatus ResolveRoomStatus(RoomStatus requestedStatus, ICollection<Bed> beds)
    {
        if (requestedStatus == RoomStatus.Maintenance)
        {
            return RoomStatus.Maintenance;
        }

        return beds.Any(b => b.Status == BedStatus.Vacant)
            ? RoomStatus.Available
            : RoomStatus.Full;
    }

    private static RoomDto MapToDto(Room room)
    {
        var beds = room.Beds
            .OrderBy(b => b.BedLabel)
            .Select(b =>
            {
                var activeTenant = b.Tenants.FirstOrDefault();
                return new BedDto(
                    b.Id,
                    b.BedLabel,
                    b.Status.ToString(),
                    activeTenant?.Id,
                    activeTenant?.FullName);
            })
            .ToList();

        var occupiedCount = beds.Count(b => b.Status == nameof(BedStatus.Occupied));
        var availableCount = beds.Count(b => b.Status == nameof(BedStatus.Vacant));

        return new RoomDto(
            room.Id,
            room.PropertyId,
            room.Property.Name,
            room.RoomNumber,
            room.Floor,
            room.TotalBeds,
            occupiedCount,
            availableCount,
            room.MonthlyRentPerBed,
            room.Status.ToString(),
            beds);
    }
}
