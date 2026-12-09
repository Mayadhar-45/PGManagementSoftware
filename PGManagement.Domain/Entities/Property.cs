using PGManagement.Domain.Common;
using PGManagement.Domain.Enums;

namespace PGManagement.Domain.Entities;

public class Property : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public PropertyType PropertyType { get; set; } = PropertyType.BoysPG;
    public string AddressLine1 { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string? PinCode { get; set; }
    public string ContactNumber { get; set; } = string.Empty;
    public int TotalFloors { get; set; } = 1;
    public string? Description { get; set; }
    public int DefaultRentDueDay { get; set; } = 5;
    public decimal DefaultSecurityDeposit { get; set; }
    public bool IsActive { get; set; } = true;

    public Organization Organization { get; set; } = null!;
    public ICollection<Room> Rooms { get; set; } = [];
    public ICollection<Tenant> Tenants { get; set; } = [];
    public ICollection<Expense> Expenses { get; set; } = [];
}
