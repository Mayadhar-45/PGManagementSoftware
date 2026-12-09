using PGManagement.Application.DTOs.Subscriptions;

namespace PGManagement.Application.Services;

public interface INotificationService
{
    Task<IReadOnlyList<OwnerNotificationDto>> GetMyNotificationsAsync(CancellationToken cancellationToken = default);
    Task MarkReadAsync(Guid id, CancellationToken cancellationToken = default);
}
