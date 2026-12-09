using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PGManagement.Domain.Entities;

namespace PGManagement.Infrastructure.Persistence.Configurations;

public sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("Organizations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.SubscriptionPlan).HasMaxLength(50).IsRequired();
    }
}

public sealed class OwnerUserConfiguration : IEntityTypeConfiguration<OwnerUser>
{
    public void Configure(EntityTypeBuilder<OwnerUser> builder)
    {
        builder.ToTable("OwnerUsers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(200).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        builder.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();

        builder.HasIndex(x => x.Email).IsUnique();
        builder.HasIndex(x => x.OrganizationId);

        builder.HasOne(x => x.Organization)
            .WithMany(o => o.Users)
            .HasForeignKey(x => x.OrganizationId);
    }
}

public sealed class PropertyConfiguration : IEntityTypeConfiguration<Property>
{
    public void Configure(EntityTypeBuilder<Property> builder)
    {
        builder.ToTable("Properties");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.AddressLine1).HasMaxLength(250).IsRequired();
        builder.Property(x => x.City).HasMaxLength(100).IsRequired();
        builder.Property(x => x.State).HasMaxLength(100).IsRequired();
        builder.Property(x => x.PinCode).HasMaxLength(10);
        builder.Property(x => x.ContactNumber).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.DefaultSecurityDeposit).HasPrecision(18, 2);

        builder.HasIndex(x => new { x.OrganizationId, x.Name });

        builder.HasOne(x => x.Organization)
            .WithMany(o => o.Properties)
            .HasForeignKey(x => x.OrganizationId);
    }
}

public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RoomNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Floor).HasMaxLength(30).IsRequired();
        builder.Property(x => x.MonthlyRentPerBed).HasPrecision(18, 2);

        builder.HasIndex(x => new { x.OrganizationId, x.PropertyId, x.RoomNumber }).IsUnique();

        builder.HasOne(x => x.Property)
            .WithMany(p => p.Rooms)
            .HasForeignKey(x => x.PropertyId);
    }
}

public sealed class BedConfiguration : IEntityTypeConfiguration<Bed>
{
    public void Configure(EntityTypeBuilder<Bed> builder)
    {
        builder.ToTable("Beds");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.BedLabel).HasMaxLength(30).IsRequired();

        builder.HasIndex(x => new { x.OrganizationId, x.RoomId, x.BedLabel }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.PropertyId, x.Status });

        builder.HasOne(x => x.Room)
            .WithMany(r => r.Beds)
            .HasForeignKey(x => x.RoomId);
    }
}

public sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("Tenants");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.MobileNumber).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(200);
        builder.Property(x => x.CurrentAddress).HasMaxLength(300);
        builder.Property(x => x.PermanentAddress).HasMaxLength(300);
        builder.Property(x => x.City).HasMaxLength(100);
        builder.Property(x => x.State).HasMaxLength(100);
        builder.Property(x => x.PinCode).HasMaxLength(10);
        builder.Property(x => x.EmergencyContactName).HasMaxLength(150);
        builder.Property(x => x.EmergencyContactRelationship).HasMaxLength(60);
        builder.Property(x => x.EmergencyContactNumber).HasMaxLength(20);
        builder.Property(x => x.MonthlyRent).HasPrecision(18, 2);
        builder.Property(x => x.SecurityDeposit).HasPrecision(18, 2);

        builder.HasIndex(x => new { x.OrganizationId, x.PropertyId, x.Status });
        builder.HasIndex(x => new { x.OrganizationId, x.MobileNumber });

        // Prevent two active/notice-period tenants from occupying the same bed at the DB level
        builder.HasIndex(x => x.BedId)
            .IsUnique()
            .HasFilter("[BedId] IS NOT NULL AND [Status] IN (1, 2)");

        builder.HasIndex(x => x.SourceRegistrationId)
            .IsUnique()
            .HasFilter("[SourceRegistrationId] IS NOT NULL");

        builder.HasOne(x => x.Property)
            .WithMany(p => p.Tenants)
            .HasForeignKey(x => x.PropertyId);

        builder.HasOne(x => x.Room)
            .WithMany()
            .HasForeignKey(x => x.RoomId);

        builder.HasOne(x => x.Bed)
            .WithMany(b => b.Tenants)
            .HasForeignKey(x => x.BedId);

        builder.HasOne(x => x.SourceRegistration)
            .WithMany()
            .HasForeignKey(x => x.SourceRegistrationId);
    }
}

public sealed class TenantRegistrationConfiguration : IEntityTypeConfiguration<TenantRegistration>
{
    public void Configure(EntityTypeBuilder<TenantRegistration> builder)
    {
        builder.ToTable("TenantRegistrations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
        builder.Property(x => x.RejectionReason).HasMaxLength(500);
        builder.Property(x => x.FullName).HasMaxLength(150);
        builder.Property(x => x.MobileNumber).HasMaxLength(20);
        builder.Property(x => x.Email).HasMaxLength(200);
        builder.Property(x => x.CurrentAddress).HasMaxLength(300);
        builder.Property(x => x.PermanentAddress).HasMaxLength(300);
        builder.Property(x => x.City).HasMaxLength(100);
        builder.Property(x => x.State).HasMaxLength(100);
        builder.Property(x => x.PinCode).HasMaxLength(10);
        builder.Property(x => x.EmergencyContactName).HasMaxLength(150);
        builder.Property(x => x.EmergencyContactRelationship).HasMaxLength(60);
        builder.Property(x => x.EmergencyContactNumber).HasMaxLength(20);

        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.PropertyId, x.Status });

        builder.HasOne(x => x.Property)
            .WithMany()
            .HasForeignKey(x => x.PropertyId);

        builder.HasOne(x => x.PreferredRoom)
            .WithMany()
            .HasForeignKey(x => x.PreferredRoomId);

        builder.HasOne(x => x.PreferredBed)
            .WithMany()
            .HasForeignKey(x => x.PreferredBedId);
    }
}

public sealed class TenantDocumentConfiguration : IEntityTypeConfiguration<TenantDocument>
{
    public void Configure(EntityTypeBuilder<TenantDocument> builder)
    {
        builder.ToTable("TenantDocuments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.StoredFileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.StorageRelativePath).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(100).IsRequired();

        builder.HasIndex(x => new { x.OrganizationId, x.TenantRegistrationId });
        builder.HasIndex(x => new { x.OrganizationId, x.TenantId });

        builder.HasOne(x => x.TenantRegistration)
            .WithMany(r => r.Documents)
            .HasForeignKey(x => x.TenantRegistrationId);

        builder.HasOne(x => x.Tenant)
            .WithMany(t => t.Documents)
            .HasForeignKey(x => x.TenantId);
    }
}

public sealed class RentRecordConfiguration : IEntityTypeConfiguration<RentRecord>
{
    public void Configure(EntityTypeBuilder<RentRecord> builder)
    {
        builder.ToTable("RentRecords");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DueAmount).HasPrecision(18, 2);
        builder.Property(x => x.PaidAmount).HasPrecision(18, 2);

        builder.HasIndex(x => new { x.OrganizationId, x.TenantId, x.BillingYear, x.BillingMonth }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.BillingYear, x.BillingMonth, x.Status });

        builder.HasOne(x => x.Property)
            .WithMany()
            .HasForeignKey(x => x.PropertyId);

        builder.HasOne(x => x.Tenant)
            .WithMany(t => t.RentRecords)
            .HasForeignKey(x => x.TenantId);
    }
}

public sealed class RentPaymentConfiguration : IEntityTypeConfiguration<RentPayment>
{
    public void Configure(EntityTypeBuilder<RentPayment> builder)
    {
        builder.ToTable("RentPayments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.ReferenceNumber).HasMaxLength(100);
        builder.Property(x => x.Notes).HasMaxLength(300);

        builder.HasIndex(x => new { x.OrganizationId, x.PaymentDate });
        builder.HasIndex(x => new { x.OrganizationId, x.TenantId });

        builder.HasOne(x => x.RentRecord)
            .WithMany(r => r.Payments)
            .HasForeignKey(x => x.RentRecordId);

        builder.HasOne(x => x.Tenant)
            .WithMany()
            .HasForeignKey(x => x.TenantId);
    }
}

public sealed class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.ToTable("Expenses");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();

        builder.HasIndex(x => new { x.OrganizationId, x.PropertyId, x.ExpenseDate });

        builder.HasOne(x => x.Property)
            .WithMany(p => p.Expenses)
            .HasForeignKey(x => x.PropertyId);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Action).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.DetailsJson).HasMaxLength(2000);
        builder.Property(x => x.IpAddress).HasMaxLength(64);

        builder.HasIndex(x => new { x.OrganizationId, x.CreatedAtUtc });
    }
}

public sealed class SubscriptionPlanConfiguration : IEntityTypeConfiguration<SubscriptionPlan>
{
    public void Configure(EntityTypeBuilder<SubscriptionPlan> builder)
    {
        builder.ToTable("SubscriptionPlans");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Tagline).HasMaxLength(200).IsRequired();
        builder.Property(x => x.MonthlyPriceInr).HasPrecision(18, 2);
        builder.Property(x => x.YearlyPriceInr).HasPrecision(18, 2);

        builder.HasIndex(x => x.Code).IsUnique();
    }
}

public sealed class SubscriptionPlanEntitlementConfiguration : IEntityTypeConfiguration<SubscriptionPlanEntitlement>
{
    public void Configure(EntityTypeBuilder<SubscriptionPlanEntitlement> builder)
    {
        builder.ToTable("SubscriptionPlanEntitlements");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FeatureKey).HasMaxLength(80).IsRequired();
        builder.Property(x => x.DisplayName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(60).IsRequired();

        builder.HasIndex(x => new { x.SubscriptionPlanId, x.FeatureKey }).IsUnique();

        builder.HasOne(x => x.SubscriptionPlan)
            .WithMany(p => p.Entitlements)
            .HasForeignKey(x => x.SubscriptionPlanId);
    }
}

public sealed class OrganizationSubscriptionConfiguration : IEntityTypeConfiguration<OrganizationSubscription>
{
    public void Configure(EntityTypeBuilder<OrganizationSubscription> builder)
    {
        builder.ToTable("OrganizationSubscriptions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AdminNotes).HasMaxLength(500);

        builder.HasIndex(x => new { x.OrganizationId, x.Status });

        builder.HasOne(x => x.Organization)
            .WithMany(o => o.Subscriptions)
            .HasForeignKey(x => x.OrganizationId);

        builder.HasOne(x => x.SubscriptionPlan)
            .WithMany(p => p.Subscriptions)
            .HasForeignKey(x => x.SubscriptionPlanId);
    }
}

public sealed class SubscriptionTransactionConfiguration : IEntityTypeConfiguration<SubscriptionTransaction>
{
    public void Configure(EntityTypeBuilder<SubscriptionTransaction> builder)
    {
        builder.ToTable("SubscriptionTransactions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AmountInr).HasPrecision(18, 2);
        builder.Property(x => x.InvoiceNumber).HasMaxLength(60).IsRequired();
        builder.Property(x => x.PaymentReference).HasMaxLength(120);
        builder.Property(x => x.PaymentMethod).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.HasIndex(x => x.InvoiceNumber).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.CreatedAtUtc });

        builder.HasOne(x => x.OrganizationSubscription)
            .WithMany(s => s.Transactions)
            .HasForeignKey(x => x.OrganizationSubscriptionId);

        builder.HasOne(x => x.SubscriptionPlan)
            .WithMany()
            .HasForeignKey(x => x.SubscriptionPlanId);
    }
}

public sealed class OwnerNotificationConfiguration : IEntityTypeConfiguration<OwnerNotification>
{
    public void Configure(EntityTypeBuilder<OwnerNotification> builder)
    {
        builder.ToTable("OwnerNotifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DeduplicationKey).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(500).IsRequired();

        builder.HasIndex(x => new { x.OrganizationId, x.DeduplicationKey }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.IsRead, x.CreatedAtUtc });
    }
}

public sealed class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> builder)
    {
        builder.ToTable("SystemSettings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Key).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Value).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(250);

        builder.HasIndex(x => x.Key).IsUnique();
    }
}
