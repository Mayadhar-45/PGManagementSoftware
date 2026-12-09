using System.ComponentModel.DataAnnotations;
using PGManagement.Domain.Enums;

namespace PGManagement.Application.DTOs.Properties;

public class CreatePropertyRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [EnumDataType(typeof(PropertyType))]
    public PropertyType PropertyType { get; set; } = PropertyType.BoysPG;

    [Required, StringLength(250, MinimumLength = 4)]
    public string AddressLine1 { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 2)]
    public string City { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 2)]
    public string State { get; set; } = string.Empty;

    [StringLength(10)]
    public string? PinCode { get; set; }

    [Required, RegularExpression(@"^\+?[0-9\s\-]{10,15}$", ErrorMessage = "Enter a valid contact number (10–15 digits).")]
    public string ContactNumber { get; set; } = string.Empty;

    [Range(1, 100)]
    public int TotalFloors { get; set; } = 1;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(1, 28)]
    public int DefaultRentDueDay { get; set; } = 5;

    [Range(0, 1_000_000)]
    public decimal DefaultSecurityDeposit { get; set; }
}

public sealed class UpdatePropertyRequest : CreatePropertyRequest
{
    public bool IsActive { get; set; } = true;
}

public sealed record PropertyDto(
    Guid Id,
    string Name,
    string PropertyType,
    string AddressLine1,
    string City,
    string State,
    string? PinCode,
    string ContactNumber,
    int TotalFloors,
    string? Description,
    int DefaultRentDueDay,
    decimal DefaultSecurityDeposit,
    bool IsActive,
    int TotalRooms,
    int TotalBeds,
    int OccupiedBeds,
    int AvailableBeds,
    DateTime CreatedAtUtc);
