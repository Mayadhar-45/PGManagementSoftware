using PGManagement.Domain.Common;

namespace PGManagement.Domain.Entities;

public class SubscriptionPlanEntitlement : BaseEntity
{
    public Guid SubscriptionPlanId { get; set; }
    public string FeatureKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public int? UsageLimit { get; set; }

    public SubscriptionPlan SubscriptionPlan { get; set; } = null!;
}
