using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Enums;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services.Helpers;

internal static class BedAllocationHelper
{
    public static async Task<(Room Room, Bed Bed)> AllocateVacantBedAsync(
        IApplicationDbContext dbContext,
        Guid propertyId,
        Guid roomId,
        Guid bedId,
        CancellationToken cancellationToken)
    {
        var room = await dbContext.Rooms
            .Include(r => r.Beds)
            .FirstOrDefaultAsync(r => r.Id == roomId && r.PropertyId == propertyId, cancellationToken)
            ?? throw new NotFoundException("Selected room was not found in this property.");

        if (room.Status == RoomStatus.Maintenance)
        {
            throw new ConflictException($"Room '{room.RoomNumber}' is currently under maintenance.");
        }

        var bed = room.Beds.FirstOrDefault(b => b.Id == bedId)
            ?? throw new NotFoundException("Selected bed was not found in this room.");

        if (bed.Status != BedStatus.Vacant)
        {
            throw new ConflictException($"Bed '{bed.BedLabel}' in Room '{room.RoomNumber}' is not vacant.");
        }

        bed.Status = BedStatus.Occupied;
        RefreshRoomStatus(room);

        return (room, bed);
    }

    public static async Task ReleaseBedAsync(
        IApplicationDbContext dbContext,
        Guid? roomId,
        Guid? bedId,
        CancellationToken cancellationToken)
    {
        if (!roomId.HasValue || !bedId.HasValue)
        {
            return;
        }

        var room = await dbContext.Rooms
            .Include(r => r.Beds)
            .FirstOrDefaultAsync(r => r.Id == roomId.Value, cancellationToken);

        if (room is null)
        {
            return;
        }

        var bed = room.Beds.FirstOrDefault(b => b.Id == bedId.Value);
        if (bed is not null && bed.Status == BedStatus.Occupied)
        {
            bed.Status = BedStatus.Vacant;
        }

        RefreshRoomStatus(room);
    }

    public static void RefreshRoomStatus(Room room)
    {
        if (room.Status == RoomStatus.Maintenance)
        {
            return;
        }

        room.Status = room.Beds.Any(b => b.Status == BedStatus.Vacant)
            ? RoomStatus.Available
            : RoomStatus.Full;
    }
}
