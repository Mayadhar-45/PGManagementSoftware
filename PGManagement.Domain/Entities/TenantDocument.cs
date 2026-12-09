using PGManagement.Domain.Common;
using PGManagement.Domain.Enums;

namespace PGManagement.Domain.Entities;

public class TenantDocument : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid? TenantRegistrationId { get; set; }
    public Guid? TenantId { get; set; }
    public DocumentType DocumentType { get; set; }

    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string StorageRelativePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }

    public TenantRegistration? TenantRegistration { get; set; }
    public Tenant? Tenant { get; set; }
}
