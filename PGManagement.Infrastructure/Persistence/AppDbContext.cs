using System.Reflection;
using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Domain.Common;
using PGManagement.Domain.Entities;

namespace PGManagement.Infrastructure.Persistence;

public class AppDbContext(
    DbContextOptions<AppDbContext> options,
    ICurrentTenantService currentTenantService) : DbContext(options), IApplicationDbContext
{
    private readonly ICurrentTenantService _currentTenantService = currentTenantService;
    private Guid? CurrentOrganizationId => _currentTenantService.OrganizationId;

    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OwnerUser> OwnerUsers => Set<OwnerUser>();
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Bed> Beds => Set<Bed>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantRegistration> TenantRegistrations => Set<TenantRegistration>();
    public DbSet<TenantDocument> TenantDocuments => Set<TenantDocument>();
    public DbSet<RentRecord> RentRecords => Set<RentRecord>();
    public DbSet<RentPayment> RentPayments => Set<RentPayment>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<SubscriptionPlanEntitlement> SubscriptionPlanEntitlements => Set<SubscriptionPlanEntitlement>();
    public DbSet<OrganizationSubscription> OrganizationSubscriptions => Set<OrganizationSubscription>();
    public DbSet<SubscriptionTransaction> SubscriptionTransactions => Set<SubscriptionTransaction>();
    public DbSet<OwnerNotification> OwnerNotifications => Set<OwnerNotification>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Enforce Restrict on all FKs to prevent accidental cascade deletion of financial/occupancy history
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }

        // Fail-closed multi-tenant global query filter for every ITenantEntity
        var setFilterMethod = typeof(AppDbContext).GetMethod(
            nameof(SetTenantQueryFilter),
            BindingFlags.NonPublic | BindingFlags.Instance)!;

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType))
            {
                setFilterMethod.MakeGenericMethod(entityType.ClrType).Invoke(this, [modelBuilder]);
            }
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        var currentOrgId = _currentTenantService.OrganizationId;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.CreatedAtUtc == default)
                {
                    entry.Entity.CreatedAtUtc = utcNow;
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = utcNow;
            }
        }

        foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.OrganizationId == Guid.Empty)
            {
                if (!currentOrgId.HasValue || currentOrgId.Value == Guid.Empty)
                {
                    throw new InvalidOperationException(
                        $"Cannot persist tenant entity '{entry.Entity.GetType().Name}' without an OrganizationId.");
                }

                entry.Entity.OrganizationId = currentOrgId.Value;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    private void SetTenantQueryFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantEntity
    {
        modelBuilder.Entity<TEntity>()
            .HasQueryFilter(e => CurrentOrganizationId.HasValue && e.OrganizationId == CurrentOrganizationId.Value);
    }
}
