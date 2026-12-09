using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PGManagement.Domain.Constants;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Enums;

namespace PGManagement.Infrastructure.Persistence;

public static class SubscriptionCatalogSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("SubscriptionCatalogSeeder");

        await db.Database.MigrateAsync();

        var defaultTrialSetting = await db.SystemSettings
            .FirstOrDefaultAsync(s => s.Key == "DefaultTrialDays");

        if (defaultTrialSetting is null)
        {
            db.SystemSettings.Add(new SystemSetting
            {
                Key = "DefaultTrialDays",
                Value = "30",
                Description = "Universal free trial duration in days for newly registered PG owners."
            });
            await db.SaveChangesAsync();
        }

        var existingPlans = await db.SubscriptionPlans
            .Include(p => p.Entitlements)
            .ToListAsync();

        var planSpecs = BuildPlanCatalog();
        var changedCatalog = false;

        foreach (var spec in planSpecs)
        {
            var plan = existingPlans.FirstOrDefault(p =>
                p.Code.Equals(spec.Code, StringComparison.OrdinalIgnoreCase));

            if (plan is null)
            {
                plan = new SubscriptionPlan
                {
                    Code = spec.Code,
                    Name = spec.Name,
                    Tagline = spec.Tagline,
                    MonthlyPriceInr = spec.MonthlyPriceInr,
                    YearlyPriceInr = spec.YearlyPriceInr,
                    MaxProperties = spec.MaxProperties,
                    DefaultTrialDays = spec.DefaultTrialDays,
                    SortOrder = spec.SortOrder,
                    IsActive = true
                };
                db.SubscriptionPlans.Add(plan);
                existingPlans.Add(plan);
                changedCatalog = true;
            }

            foreach (var entSpec in spec.Entitlements)
            {
                var exists = plan.Entitlements.Any(e =>
                    e.FeatureKey.Equals(entSpec.FeatureKey, StringComparison.OrdinalIgnoreCase));
                if (!exists)
                {
                    var entitlement = new SubscriptionPlanEntitlement
                    {
                        SubscriptionPlanId = plan.Id,
                        FeatureKey = entSpec.FeatureKey,
                        DisplayName = entSpec.DisplayName,
                        Category = entSpec.Category,
                        IsEnabled = entSpec.IsEnabled,
                        UsageLimit = entSpec.UsageLimit
                    };
                    db.SubscriptionPlanEntitlements.Add(entitlement);
                    plan.Entitlements.Add(entitlement);
                    changedCatalog = true;
                }
            }
        }

        if (changedCatalog)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded default SaaS subscription plans (Basic, Standard, Premium).");
        }

        // Backfill an active trial subscription for any pre-existing owner organizations created before SaaS billing tables existed
        var organizationsWithoutSub = await db.Organizations
            .IgnoreQueryFilters()
            .Where(o =>
                o.Users.Any(u => u.Role == UserRole.Owner) &&
                !db.OrganizationSubscriptions.IgnoreQueryFilters().Any(s => s.OrganizationId == o.Id))
            .ToListAsync();

        if (organizationsWithoutSub.Count > 0)
        {
            var nowUtc = DateTime.UtcNow;
            var trialDays = int.TryParse(defaultTrialSetting?.Value, out var parsed) && parsed > 0 ? parsed : 30;
            var basicPlan = existingPlans.First(p => p.Code == "Basic");
            var standardPlan = existingPlans.First(p => p.Code == "Standard");
            var premiumPlan = existingPlans.First(p => p.Code == "Premium");

            foreach (var org in organizationsWithoutSub)
            {
                var propCount = await db.Properties
                    .IgnoreQueryFilters()
                    .CountAsync(p => p.OrganizationId == org.Id);

                var chosenPlan = propCount > 1 || org.SubscriptionPlan.Equals("Premium", StringComparison.OrdinalIgnoreCase)
                    ? premiumPlan
                    : org.SubscriptionPlan.Equals("Basic", StringComparison.OrdinalIgnoreCase)
                        ? basicPlan
                        : standardPlan;

                org.SubscriptionPlan = chosenPlan.Code;
                org.HasUsedIntroductoryTrial = true;

                db.OrganizationSubscriptions.Add(new OrganizationSubscription
                {
                    OrganizationId = org.Id,
                    SubscriptionPlanId = chosenPlan.Id,
                    Status = SubscriptionStatus.Trial,
                    BillingCycle = BillingCycle.Monthly,
                    StartDateUtc = nowUtc,
                    EndDateUtc = nowUtc.AddDays(trialDays),
                    TrialEndsAtUtc = nowUtc.AddDays(trialDays),
                    IsTrialUsed = true,
                    AdminNotes = "Auto-backfilled introductory free trial."
                });
            }

            await db.SaveChangesAsync();
            logger.LogInformation("Backfilled {Count} existing organizations onto a {Days}-day free trial.",
                organizationsWithoutSub.Count, trialDays);
        }

        // Ensure legacy properties created before PropertyType/TotalFloors migration have sensible defaults
        var legacyProperties = await db.Properties
            .IgnoreQueryFilters()
            .Where(p => p.PropertyType == 0 || p.TotalFloors < 1)
            .ToListAsync();

        if (legacyProperties.Count > 0)
        {
            foreach (var prop in legacyProperties)
            {
                if (prop.PropertyType == 0)
                {
                    prop.PropertyType = PropertyType.BoysPG;
                }
                if (prop.TotalFloors < 1)
                {
                    prop.TotalFloors = 1;
                }
            }
            await db.SaveChangesAsync();
        }
    }

    private sealed record EntitlementSpec(
        string FeatureKey,
        string DisplayName,
        string Category,
        bool IsEnabled,
        int? UsageLimit = null);

    private sealed record PlanSpec(
        string Code,
        string Name,
        string Tagline,
        decimal MonthlyPriceInr,
        decimal YearlyPriceInr,
        int MaxProperties,
        int DefaultTrialDays,
        int SortOrder,
        IReadOnlyList<EntitlementSpec> Entitlements);

    private static IReadOnlyList<PlanSpec> BuildPlanCatalog()
    {
        static IReadOnlyList<EntitlementSpec> CreateEntitlements(
            HashSet<string> enabledKeys,
            int maxProperties)
        {
            var all = new (string Key, string Name, string Category, int? Limit)[]
            {
                (FeatureKeys.CoreRooms, "Room & bed availability management", "Core", null),
                (FeatureKeys.CoreTenants, "Tenant onboarding & check-in/out", "Core", null),
                (FeatureKeys.CoreRentManual, "Manual monthly rent & payment tracking", "Core", null),
                (FeatureKeys.CoreExpenses, "PG expense recording & history", "Core", null),
                (FeatureKeys.CoreRegistrationLinks, "Digital tenant registration links & review", "Core", null),
                (FeatureKeys.CoreBasicSettings, "PG profile, password & basic data export", "Core", null),

                (FeatureKeys.RentAutoGenerate, "Auto-generate monthly rent records & due dates", "Rent & Billing", null),
                (FeatureKeys.RentPartialPayments, "Partial rent payments & outstanding balance tracking", "Rent & Billing", null),
                (FeatureKeys.ManualWhatsAppReminders, "One-click WhatsApp rent reminders with message preview", "Notifications", null),
                (FeatureKeys.TenantHistory, "Tenant room transfer & detailed payment history", "Tenants", null),
                (FeatureKeys.ReportsStandard, "Monthly collection, pending, expense & occupancy reports", "Reports", null),
                (FeatureKeys.ReportsExportExcelPdf, "Download reports in CSV/Excel & printable PDF", "Reports", null),

                (FeatureKeys.MultiProperty, "Manage multiple PG buildings with strict isolation", "Multi-Property", maxProperties),
                (FeatureKeys.CombinedBusinessReports, "Combined business analytics across all properties", "Reports", null),
                (FeatureKeys.ReportsAdvancedFinancial, "Advanced financial insights & profit comparisons", "Reports", null),
                (FeatureKeys.StaffManagement, "Staff & property manager role allocation (roadmap)", "Team", null),
                (FeatureKeys.PrioritySupport, "Priority onboarding & business support", "Support", null),

                // Honest gating: Phase 2 integrations are disabled in catalog until configured
                (FeatureKeys.WhatsAppAutomation, "Automated scheduled WhatsApp reminders (Phase 2)", "Automation", null),
                (FeatureKeys.OnlineRentPayment, "Razorpay online rent links & webhook verification (Phase 2)", "Payments", null)
            };

            return all.Select(item => new EntitlementSpec(
                item.Key,
                item.Name,
                item.Category,
                enabledKeys.Contains(item.Key),
                item.Limit)).ToList();
        }

        var basicKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            FeatureKeys.CoreRooms,
            FeatureKeys.CoreTenants,
            FeatureKeys.CoreRentManual,
            FeatureKeys.CoreExpenses,
            FeatureKeys.CoreRegistrationLinks,
            FeatureKeys.CoreBasicSettings
        };

        var standardKeys = new HashSet<string>(basicKeys, StringComparer.OrdinalIgnoreCase)
        {
            FeatureKeys.RentAutoGenerate,
            FeatureKeys.RentPartialPayments,
            FeatureKeys.ManualWhatsAppReminders,
            FeatureKeys.TenantHistory,
            FeatureKeys.ReportsStandard,
            FeatureKeys.ReportsExportExcelPdf
        };

        var premiumKeys = new HashSet<string>(standardKeys, StringComparer.OrdinalIgnoreCase)
        {
            FeatureKeys.MultiProperty,
            FeatureKeys.CombinedBusinessReports,
            FeatureKeys.ReportsAdvancedFinancial,
            FeatureKeys.StaffManagement,
            FeatureKeys.PrioritySupport
        };

        return
        [
            new PlanSpec(
                "Basic",
                "Basic",
                "Essential daily PG operations for single-building owners",
                299m,
                2990m,
                1,
                30,
                1,
                CreateEntitlements(basicKeys, 1)),
            new PlanSpec(
                "Standard",
                "Standard",
                "Automated rent generation, partial payments, reminders & reports",
                399m,
                3990m,
                1,
                30,
                2,
                CreateEntitlements(standardKeys, 1)),
            new PlanSpec(
                "Premium",
                "Premium",
                "Multi-property PG management & combined business reporting",
                699m,
                6990m,
                25,
                30,
                3,
                CreateEntitlements(premiumKeys, 25))
        ];
    }
}
