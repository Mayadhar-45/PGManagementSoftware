namespace PGManagement.Application.Common.Interfaces;

/// <summary>
/// Provides the authenticated organization (tenant), user identity, and request metadata.
/// </summary>
public interface ICurrentTenantService
{
    Guid? OrganizationId { get; }
    Guid? UserId { get; }
    string? IpAddress { get; }
}
