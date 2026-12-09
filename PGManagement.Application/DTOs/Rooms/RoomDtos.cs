using System.ComponentModel.DataAnnotations;
using PGManagement.Domain.Enums;

namespace PGManagement.Application.DTOs.Rooms;

public sealed class CreateRoomRequest
{
    [Required]
    public Guid PropertyId { get; set; }

    [Required, StringLength(30, MinimumLength = 1)]
    public string RoomNumber { get; set; } = string.Empty;

    [Required, StringLength(30, MinimumLength = 1)]
    public string Floor { get; set; } = string.Empty;

    [Range(1, 20)]
    public int TotalBeds { get; set; }

    [Range(100, 500_000)]
    public decimal MonthlyRentPerBed { get; set; }
}

public sealed class UpdateRoomRequest
{
    [Required, StringLength(30, MinimumLength = 1)]
    public string RoomNumber { get; set; } = string.Empty;

    [Required, StringLength(30, MinimumLength = 1)]
    public string Floor { get; set; } = string.Empty;

    [Range(1, 20)]
    public int TotalBeds { get; set; }

    [Range(100, 500_000)]
    public decimal MonthlyRentPerBed { get; set; }

    [EnumDataType(typeof(RoomStatus))]
    public RoomStatus Status { get; set; } = RoomStatus.Available;
}

public sealed record BedDto(
    Guid Id,
    string BedLabel,
    string Status,
    Guid? CurrentTenantId,
    string? CurrentTenantName);

public sealed record RoomDto(
    Guid Id,
    Guid PropertyId,
    string PropertyName,
    string RoomNumber,
    string Floor,
    int TotalBeds,
    int OccupiedBeds,
    int AvailableBeds,
    decimal MonthlyRentPerBed,
    string Status,
    IReadOnlyList<BedDto> Beds);
