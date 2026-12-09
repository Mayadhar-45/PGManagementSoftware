using PGManagement.Application.DTOs.Subscriptions;
using PGManagement.Application.DTOs.SuperAdmin;
using PGManagement.Domain.Enums;

namespace PGManagement.Application.Services;

public interface ISuperAdminService
{
    Task<SuperAdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SuperAdminOwnerDto>> GetOwnersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SuperAdminPropertyDto>> GetPropertiesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SuperAdminSubscriptionDto>> GetSubscriptionsAsync(SubscriptionStatus? status = null, CancellationToken cancellationToken = default);
    Task<SuperAdminSubscriptionDto> ActivateSubscriptionAsync(Guid organizationId, ActivateSubscriptionRequest request, CancellationToken cancellationToken = default);
    Task<SuperAdminSubscriptionDto> ExtendSubscriptionAsync(Guid organizationId, ExtendSubscriptionRequest request, CancellationToken cancellationToken = default);
    Task<SuperAdminSubscriptionDto> UpdateSubscriptionStatusAsync(Guid organizationId, UpdateSubscriptionStatusRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SubscriptionPlanDto>> GetAllPlansAsync(CancellationToken cancellationToken = default);
    Task<SubscriptionPlanDto> UpdatePlanAsync(Guid planId, UpdateSubscriptionPlanRequest request, CancellationToken cancellationToken = default);
    Task<int> GetDefaultTrialDaysAsync(CancellationToken cancellationToken = default);
    Task UpdateDefaultTrialDaysAsync(UpdateTrialSettingRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SuperAdminTransactionDto>> GetTransactionsAsync(CancellationToken cancellationToken = default);
}
