using PGManagement.Application.DTOs.Rooms;

namespace PGManagement.Application.Services;

public interface IRoomService
{
    Task<IReadOnlyList<RoomDto>> GetAllAsync(Guid? propertyId = null, CancellationToken cancellationToken = default);
    Task<RoomDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<RoomDto> CreateAsync(CreateRoomRequest request, CancellationToken cancellationToken = default);
    Task<RoomDto> UpdateAsync(Guid id, UpdateRoomRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
