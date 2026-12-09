using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Application.DTOs.Subscriptions;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services;

public sealed class NotificationService(
    IApplicationDbContext dbContext,
    IFeatureEntitlementService entitlementService) : INotificationService
{
    public async Task<IReadOnlyList<OwnerNotificationDto>> GetMyNotificationsAsync(
        CancellationToken cancellationToken = default)
    {
        // Sync trial expiry / 7-day / 3-day reminders before reading
        await entitlementService.GetCurrentContextAsync(cancellationToken);

        return await dbContext.OwnerNotifications
            .AsNoTracking()
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(20)
            .Select(n => new OwnerNotificationDto(
                n.Id,
                n.NotificationType.ToString(),
                n.Title,
                n.Message,
                n.IsRead,
                n.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task MarkReadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var notification = await dbContext.OwnerNotifications
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken)
            ?? throw new NotFoundException("Notification not found.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAtUtc = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
