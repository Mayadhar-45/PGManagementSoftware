using System.ComponentModel.DataAnnotations;
using PGManagement.Domain.Enums;

namespace PGManagement.Application.DTOs.Tenants;

public sealed class CreateTenantRequest
{
    [Required]
    public Guid PropertyId { get; set; }

    [Required]
    public Guid RoomId { get; set; }

    [Required]
    public Guid BedId { get; set; }

    [Required, StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Enter a valid 10-digit Indian mobile number.")]
    public string MobileNumber { get; set; } = string.Empty;

    [EmailAddress, StringLength(200)]
    public string? Email { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    [StringLength(300)]
    public string? CurrentAddress { get; set; }

    [StringLength(300)]
    public string? PermanentAddress { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [StringLength(100)]
    public string? State { get; set; }

    [RegularExpression(@"^[1-9]\d{5}$", ErrorMessage = "Enter a valid 6-digit Indian PIN code.")]
    public string? PinCode { get; set; }

    [StringLength(150)]
    public string? EmergencyContactName { get; set; }

    [StringLength(60)]
    public string? EmergencyContactRelationship { get; set; }

    [RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Enter a valid 10-digit emergency contact number.")]
    public string? EmergencyContactNumber { get; set; }

    [Required]
    public DateOnly JoiningDate { get; set; }

    [Range(100, 500_000)]
    public decimal MonthlyRent { get; set; }

    [Range(0, 1_000_000)]
    public decimal SecurityDeposit { get; set; }
}

public sealed class UpdateTenantRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Enter a valid 10-digit Indian mobile number.")]
    public string MobileNumber { get; set; } = string.Empty;

    [EmailAddress, StringLength(200)]
    public string? Email { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    [StringLength(300)]
    public string? CurrentAddress { get; set; }

    [StringLength(300)]
    public string? PermanentAddress { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [StringLength(100)]
    public string? State { get; set; }

    [RegularExpression(@"^[1-9]\d{5}$", ErrorMessage = "Enter a valid 6-digit Indian PIN code.")]
    public string? PinCode { get; set; }

    [StringLength(150)]
    public string? EmergencyContactName { get; set; }

    [StringLength(60)]
    public string? EmergencyContactRelationship { get; set; }

    [RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Enter a valid 10-digit emergency contact number.")]
    public string? EmergencyContactNumber { get; set; }

    [Range(100, 500_000)]
    public decimal MonthlyRent { get; set; }

    [Range(0, 1_000_000)]
    public decimal SecurityDeposit { get; set; }

    public Guid? RoomId { get; set; }
    public Guid? BedId { get; set; }

    [EnumDataType(typeof(TenantStatus))]
    public TenantStatus Status { get; set; } = TenantStatus.Active;
}

public sealed class VacateTenantRequest
{
    [Required]
    public DateOnly VacatingDate { get; set; }
}

public sealed record TenantDocumentDto(
    Guid Id,
    string DocumentType,
    string OriginalFileName,
    string ContentType,
    long FileSizeBytes,
    DateTime CreatedAtUtc);

public sealed record TenantSummaryDto(
    Guid Id,
    Guid PropertyId,
    string PropertyName,
    Guid? RoomId,
    string? RoomNumber,
    Guid? BedId,
    string? BedLabel,
    string FullName,
    string MobileNumber,
    DateOnly JoiningDate,
    DateOnly? VacatingDate,
    decimal MonthlyRent,
    decimal SecurityDeposit,
    string Status);

public sealed record TenantDetailDto(
    Guid Id,
    Guid PropertyId,
    string PropertyName,
    Guid? RoomId,
    string? RoomNumber,
    Guid? BedId,
    string? BedLabel,
    string FullName,
    string MobileNumber,
    string? Email,
    DateOnly? DateOfBirth,
    string? CurrentAddress,
    string? PermanentAddress,
    string? City,
    string? State,
    string? PinCode,
    string? EmergencyContactName,
    string? EmergencyContactRelationship,
    string? EmergencyContactNumber,
    DateOnly JoiningDate,
    DateOnly? VacatingDate,
    decimal MonthlyRent,
    decimal SecurityDeposit,
    string Status,
    Guid? SourceRegistrationId,
    IReadOnlyList<TenantDocumentDto> Documents);
