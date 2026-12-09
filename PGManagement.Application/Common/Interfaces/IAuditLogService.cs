namespace PGManagement.Application.Common.Interfaces;

public interface IAuditLogService
{
    Task LogAsync(
        Guid organizationId,
        Guid? actorUserId,
        string action,
        string entityName,
        Guid? entityId = null,
        object? details = null,
        CancellationToken cancellationToken = default);
}
