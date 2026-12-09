using PGManagement.Domain.Common;
using PGManagement.Domain.Enums;

namespace PGManagement.Domain.Entities;

public class SubscriptionTransaction : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid OrganizationSubscriptionId { get; set; }
    public Guid SubscriptionPlanId { get; set; }
    public BillingCycle BillingCycle { get; set; } = BillingCycle.Monthly;
    public decimal AmountInr { get; set; }
    public SubscriptionTransactionStatus Status { get; set; } = SubscriptionTransactionStatus.Pending;
    public string InvoiceNumber { get; set; } = string.Empty;
    public string? PaymentReference { get; set; }
    public string PaymentMethod { get; set; } = "ManualActivation";
    public DateTime? PaidAtUtc { get; set; }
    public string? Notes { get; set; }

    public OrganizationSubscription OrganizationSubscription { get; set; } = null!;
    public SubscriptionPlan SubscriptionPlan { get; set; } = null!;
}
