using PGManagement.Domain.Common;

namespace PGManagement.Domain.Entities;

public class AuditLog : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid? ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string? DetailsJson { get; set; }
    public string? IpAddress { get; set; }
}
