using System.ComponentModel.DataAnnotations;

namespace PGManagement.Application.DTOs.Registrations;

public sealed class CreateRegistrationLinkRequest
{
    [Required]
    public Guid PropertyId { get; set; }

    public Guid? PreferredRoomId { get; set; }
    public Guid? PreferredBedId { get; set; }

    [Range(1, 720)]
    public int ExpiryHours { get; set; } = 72;
}

public sealed record CreateRegistrationLinkResponse(
    Guid RegistrationId,
    string RawToken,
    string RelativePath,
    DateTime ExpiresAtUtc,
    string Status);

public sealed record RegistrationSummaryDto(
    Guid Id,
    Guid PropertyId,
    string PropertyName,
    string Status,
    DateTime ExpiresAtUtc,
    bool IsRevoked,
    string? FullName,
    string? MobileNumber,
    DateOnly? ExpectedJoiningDate,
    DateTime? SubmittedAtUtc,
    int DocumentCount,
    DateTime CreatedAtUtc);

public sealed record RegistrationDetailDto(
    Guid Id,
    Guid PropertyId,
    string PropertyName,
    Guid? PreferredRoomId,
    string? PreferredRoomNumber,
    Guid? PreferredBedId,
    string? PreferredBedLabel,
    string Status,
    DateTime ExpiresAtUtc,
    bool IsRevoked,
    DateTime? SubmittedAtUtc,
    DateTime? ReviewedAtUtc,
    string? RejectionReason,
    string? FullName,
    string? MobileNumber,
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
    DateOnly? ExpectedJoiningDate,
    IReadOnlyList<PGManagement.Application.DTOs.Tenants.TenantDocumentDto> Documents);

public sealed class ApproveRegistrationRequest
{
    [Required]
    public Guid RoomId { get; set; }

    [Required]
    public Guid BedId { get; set; }

    [Required]
    public DateOnly JoiningDate { get; set; }

    [Range(100, 500_000)]
    public decimal MonthlyRent { get; set; }

    [Range(0, 1_000_000)]
    public decimal SecurityDeposit { get; set; }
}

public sealed class RejectRegistrationRequest
{
    [Required, StringLength(500, MinimumLength = 3)]
    public string Reason { get; set; } = string.Empty;
}

public sealed record PublicRoomOptionDto(
    Guid RoomId,
    string RoomNumber,
    string Floor,
    decimal MonthlyRentPerBed,
    IReadOnlyList<PublicBedOptionDto> VacantBeds);

public sealed record PublicBedOptionDto(
    Guid BedId,
    string BedLabel);

public sealed record PublicRegistrationContextDto(
    string PropertyName,
    string City,
    Guid? PreferredRoomId,
    string? PreferredRoomNumber,
    Guid? PreferredBedId,
    string? PreferredBedLabel,
    DateTime ExpiresAtUtc,
    IReadOnlyList<PublicRoomOptionDto> AvailableRooms);

public sealed class SubmitPublicRegistrationRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Enter a valid 10-digit Indian mobile number.")]
    public string MobileNumber { get; set; } = string.Empty;

    [EmailAddress, StringLength(200)]
    public string? Email { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    [Required, StringLength(300, MinimumLength = 4)]
    public string CurrentAddress { get; set; } = string.Empty;

    [Required, StringLength(300, MinimumLength = 4)]
    public string PermanentAddress { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 2)]
    public string City { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 2)]
    public string State { get; set; } = string.Empty;

    [Required, RegularExpression(@"^[1-9]\d{5}$", ErrorMessage = "Enter a valid 6-digit Indian PIN code.")]
    public string PinCode { get; set; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 2)]
    public string EmergencyContactName { get; set; } = string.Empty;

    [Required, StringLength(60, MinimumLength = 2)]
    public string EmergencyContactRelationship { get; set; } = string.Empty;

    [Required, RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Enter a valid 10-digit emergency contact number.")]
    public string EmergencyContactNumber { get; set; } = string.Empty;

    [Required]
    public DateOnly ExpectedJoiningDate { get; set; }

    public Guid? PreferredRoomId { get; set; }
    public Guid? PreferredBedId { get; set; }
}
