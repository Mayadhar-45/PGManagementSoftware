using PGManagement.Domain.Common;
using PGManagement.Domain.Enums;

namespace PGManagement.Domain.Entities;

public class OwnerNotification : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public NotificationType NotificationType { get; set; }
    public string DeduplicationKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime? ReadAtUtc { get; set; }
}
