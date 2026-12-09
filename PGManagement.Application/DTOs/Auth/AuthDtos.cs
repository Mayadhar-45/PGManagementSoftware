using System.ComponentModel.DataAnnotations;

namespace PGManagement.Application.DTOs.Auth;

public sealed class RegisterOwnerRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string OrganizationName { get; set; } = string.Empty;

    [Required, StringLength(120, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Enter a valid 10-digit Indian mobile number.")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [StringLength(40)]
    public string PlanCode { get; set; } = "Standard";
}

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string Password { get; set; } = string.Empty;
}

public sealed class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class UpdateOwnerProfileRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Enter a valid 10-digit Indian mobile number.")]
    public string PhoneNumber { get; set; } = string.Empty;
}

public sealed record OwnerProfileDto(
    Guid UserId,
    Guid OrganizationId,
    string OrganizationName,
    string FullName,
    string Email,
    string PhoneNumber,
    string Role);

public sealed record AuthResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    OwnerProfileDto User);
