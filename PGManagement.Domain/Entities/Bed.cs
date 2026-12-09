using PGManagement.Domain.Common;
using PGManagement.Domain.Enums;

namespace PGManagement.Domain.Entities;

public class Bed : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid PropertyId { get; set; }
    public Guid RoomId { get; set; }
    public string BedLabel { get; set; } = string.Empty;
    public BedStatus Status { get; set; } = BedStatus.Vacant;

    public Room Room { get; set; } = null!;
    public ICollection<Tenant> Tenants { get; set; } = [];
}
