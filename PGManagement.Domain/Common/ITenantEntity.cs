namespace PGManagement.Domain.Common;

/// <summary>
/// Marker interface for all entities isolated by OrganizationId (multi-tenancy).
/// </summary>
public interface ITenantEntity
{
    Guid OrganizationId { get; set; }
}
