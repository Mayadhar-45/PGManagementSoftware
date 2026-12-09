using PGManagement.Domain.Common;
using PGManagement.Domain.Enums;

namespace PGManagement.Domain.Entities;

public class OrganizationSubscription : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid SubscriptionPlanId { get; set; }
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Trial;
    public BillingCycle BillingCycle { get; set; } = BillingCycle.Monthly;
    public DateTime StartDateUtc { get; set; }
    public DateTime EndDateUtc { get; set; }
    public DateTime? TrialEndsAtUtc { get; set; }
    public bool IsTrialUsed { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? AdminNotes { get; set; }

    public Organization Organization { get; set; } = null!;
    public SubscriptionPlan SubscriptionPlan { get; set; } = null!;
    public ICollection<SubscriptionTransaction> Transactions { get; set; } = [];
}
