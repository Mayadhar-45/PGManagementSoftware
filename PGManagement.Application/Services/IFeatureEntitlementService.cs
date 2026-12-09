using PGManagement.Application.DTOs.Subscriptions;

namespace PGManagement.Application.Services;

public interface IFeatureEntitlementService
{
    Task<CurrentSubscriptionDto> GetCurrentContextAsync(CancellationToken cancellationToken = default);
    Task EnsureWritableSubscriptionAsync(CancellationToken cancellationToken = default);
    Task EnsureFeatureAsync(string featureKey, CancellationToken cancellationToken = default);
    Task EnsureCanAddPropertyAsync(CancellationToken cancellationToken = default);
}
