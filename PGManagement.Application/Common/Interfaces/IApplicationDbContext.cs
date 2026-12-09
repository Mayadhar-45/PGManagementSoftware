using Microsoft.EntityFrameworkCore;
using PGManagement.Domain.Entities;

namespace PGManagement.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Organization> Organizations { get; }
    DbSet<OwnerUser> OwnerUsers { get; }
    DbSet<Property> Properties { get; }
    DbSet<Room> Rooms { get; }
    DbSet<Bed> Beds { get; }
    DbSet<Tenant> Tenants { get; }
    DbSet<TenantRegistration> TenantRegistrations { get; }
    DbSet<TenantDocument> TenantDocuments { get; }
    DbSet<RentRecord> RentRecords { get; }
    DbSet<RentPayment> RentPayments { get; }
    DbSet<Expense> Expenses { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<SubscriptionPlan> SubscriptionPlans { get; }
    DbSet<SubscriptionPlanEntitlement> SubscriptionPlanEntitlements { get; }
    DbSet<OrganizationSubscription> OrganizationSubscriptions { get; }
    DbSet<SubscriptionTransaction> SubscriptionTransactions { get; }
    DbSet<OwnerNotification> OwnerNotifications { get; }
    DbSet<SystemSetting> SystemSettings { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
