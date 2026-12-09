using System.Text.Json;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Domain.Entities;

namespace PGManagement.Infrastructure.Services;

public sealed class AuditLogService(
    IApplicationDbContext dbContext,
    ICurrentTenantService currentTenantService) : IAuditLogService
{
    public Task LogAsync(
        Guid organizationId,
        Guid? actorUserId,
        string action,
        string entityName,
        Guid? entityId = null,
        object? details = null,
        CancellationToken cancellationToken = default)
    {
        string? detailsJson = null;
        if (details is not null)
        {
            detailsJson = JsonSerializer.Serialize(details);
            if (detailsJson.Length > 2000)
            {
                detailsJson = detailsJson[..2000];
            }
        }

        var entry = new AuditLog
        {
            OrganizationId = organizationId,
            ActorUserId = actorUserId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            DetailsJson = detailsJson,
            IpAddress = currentTenantService.IpAddress
        };

        dbContext.AuditLogs.Add(entry);
        return Task.CompletedTask;
    }
}
