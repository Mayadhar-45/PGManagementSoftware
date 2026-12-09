using PGManagement.Domain.Common;
using PGManagement.Domain.Enums;

namespace PGManagement.Domain.Entities;

public class Tenant : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid PropertyId { get; set; }
    public Guid? RoomId { get; set; }
    public Guid? BedId { get; set; }
    public Guid? SourceRegistrationId { get; set; }

    public string FullName { get; set; } = string.Empty;
    public string MobileNumber { get; set; } = string.Empty;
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

    public DateOnly JoiningDate { get; set; }
    public DateOnly? VacatingDate { get; set; }
    public decimal MonthlyRent { get; set; }
    public decimal SecurityDeposit { get; set; }
    public TenantStatus Status { get; set; } = TenantStatus.Active;

    public Property Property { get; set; } = null!;
    public Room? Room { get; set; }
    public Bed? Bed { get; set; }
    public TenantRegistration? SourceRegistration { get; set; }
    public ICollection<TenantDocument> Documents { get; set; } = [];
    public ICollection<RentRecord> RentRecords { get; set; } = [];
}
