using PGManagement.Application.DTOs.Subscriptions;

namespace PGManagement.Application.Services;

public interface ISubscriptionService
{
    Task<IReadOnlyList<SubscriptionPlanDto>> GetAvailablePlansAsync(CancellationToken cancellationToken = default);
    Task<CurrentSubscriptionDto> GetCurrentAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SubscriptionTransactionDto>> GetTransactionsAsync(CancellationToken cancellationToken = default);
    Task<SubscriptionTransactionDto> RequestUpgradeAsync(ChangePlanRequest request, CancellationToken cancellationToken = default);
    Task<SubscriptionTransactionDto> RequestRenewalAsync(RenewSubscriptionRequest request, CancellationToken cancellationToken = default);
}
