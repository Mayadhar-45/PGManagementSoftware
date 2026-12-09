using PGManagement.Domain.Common;

namespace PGManagement.Domain.Entities;

public class SubscriptionPlan : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Tagline { get; set; } = string.Empty;
    public decimal MonthlyPriceInr { get; set; }
    public decimal YearlyPriceInr { get; set; }
    public int MaxProperties { get; set; } = 1;
    public int DefaultTrialDays { get; set; } = 30;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<SubscriptionPlanEntitlement> Entitlements { get; set; } = [];
    public ICollection<OrganizationSubscription> Subscriptions { get; set; } = [];
}
