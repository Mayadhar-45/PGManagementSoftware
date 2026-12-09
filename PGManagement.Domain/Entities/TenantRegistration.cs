using PGManagement.Domain.Common;
using PGManagement.Domain.Enums;

namespace PGManagement.Domain.Entities;

public class TenantRegistration : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid PropertyId { get; set; }
    public Guid? PreferredRoomId { get; set; }
    public Guid? PreferredBedId { get; set; }

    /// <summary>
    /// SHA-256 hex digest of the cryptographically random registration token.
    /// Raw tokens are never persisted in the database.
    /// </summary>
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public bool IsRevoked { get; set; }
    public RegistrationStatus Status { get; set; } = RegistrationStatus.LinkGenerated;

    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public string? RejectionReason { get; set; }

    // Submitted applicant details (nullable until form submission)
    public string? FullName { get; set; }
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public DateOnly? DateOfBirth { get; set; }

    public string? CurrentAddress { get; set; }
    public string? PermanentAddress { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PinCode { get; set; }

    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactRelationship { get; set; }
    public string? EmergencyContactNumber { get; set; }

    public DateOnly? ExpectedJoiningDate { get; set; }

    public Property Property { get; set; } = null!;
    public Room? PreferredRoom { get; set; }
    public Bed? PreferredBed { get; set; }
    public ICollection<TenantDocument> Documents { get; set; } = [];
}
