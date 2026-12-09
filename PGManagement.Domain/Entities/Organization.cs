using PGManagement.Domain.Common;

namespace PGManagement.Domain.Entities;

public class Organization : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string SubscriptionPlan { get; set; } = "Standard";
    public bool HasUsedIntroductoryTrial { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<OwnerUser> Users { get; set; } = [];
    public ICollection<Property> Properties { get; set; } = [];
    public ICollection<OrganizationSubscription> Subscriptions { get; set; } = [];
}
