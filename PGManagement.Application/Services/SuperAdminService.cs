using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Extensions;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Application.DTOs.Subscriptions;
using PGManagement.Application.DTOs.SuperAdmin;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Enums;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services;

public sealed class SuperAdminService(
    IApplicationDbContext dbContext,
    ICurrentTenantService currentTenantService,
    IAuditLogService auditLogService) : ISuperAdminService
{
    public async Task<SuperAdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var subs = await dbContext.OrganizationSubscriptions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => s.Organization.Users.Any(u => u.Role == UserRole.Owner))
            .Select(s => s.Status)
            .ToListAsync(cancellationToken);

        var totalOrgs = await dbContext.Organizations
            .IgnoreQueryFilters()
            .CountAsync(o => o.Users.Any(u => u.Role == UserRole.Owner), cancellationToken);

        var totalProperties = await dbContext.Properties
            .IgnoreQueryFilters()
            .CountAsync(cancellationToken);

        var totalRevenue = await dbContext.SubscriptionTransactions
            .IgnoreQueryFilters()
            .Where(t => t.Status == SubscriptionTransactionStatus.Paid)
            .SumAsync(t => (decimal?)t.AmountInr, cancellationToken) ?? 0m;

        return new SuperAdminOverviewDto(
            totalOrgs,
            totalProperties,
            subs.Count(s => s == SubscriptionStatus.Trial),
            subs.Count(s => s == SubscriptionStatus.Active),
            subs.Count(s => s == SubscriptionStatus.PaymentPending),
            subs.Count(s => s == SubscriptionStatus.Expired),
            subs.Count(s => s is SubscriptionStatus.Cancelled or SubscriptionStatus.Suspended),
            totalRevenue);
    }

    public async Task<IReadOnlyList<SuperAdminOwnerDto>> GetOwnersAsync(CancellationToken cancellationToken = default)
    {
        var orgs = await dbContext.Organizations
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(o => o.Users.Any(u => u.Role == UserRole.Owner))
            .Include(o => o.Users.Where(u => u.Role == UserRole.Owner))
            .Include(o => o.Properties)
            .Include(o => o.Subscriptions)
                .ThenInclude(s => s.SubscriptionPlan)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return orgs.Select(o =>
        {
            var owner = o.Users.FirstOrDefault();
            var latestSub = o.Subscriptions.OrderByDescending(s => s.CreatedAtUtc).FirstOrDefault();
            return new SuperAdminOwnerDto(
                o.Id,
                o.Name,
                owner?.FullName ?? "—",
                owner?.Email ?? "—",
                owner?.PhoneNumber ?? "—",
                o.Properties.Count,
                latestSub?.SubscriptionPlan.Code ?? o.SubscriptionPlan,
                latestSub?.SubscriptionPlan.Name ?? o.SubscriptionPlan,
                latestSub?.Status.ToString() ?? "None",
                latestSub?.EndDateUtc ?? o.CreatedAtUtc,
                latestSub?.TrialEndsAtUtc,
                o.CreatedAtUtc);
        }).ToList();
    }

    public async Task<IReadOnlyList<SuperAdminPropertyDto>> GetPropertiesAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Properties
            .IgnoreQueryFilters()
            .AsNoTracking()
            .OrderBy(p => p.Organization.Name)
            .ThenBy(p => p.Name)
            .Select(p => new SuperAdminPropertyDto(
                p.Id,
                p.OrganizationId,
                p.Organization.Name,
                p.Name,
                p.PropertyType.ToString(),
                p.City,
                p.State,
                p.TotalFloors,
                p.Rooms.Count,
                p.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SuperAdminSubscriptionDto>> GetSubscriptionsAsync(
        SubscriptionStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.OrganizationSubscriptions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(s => s.Organization)
                .ThenInclude(o => o.Users.Where(u => u.Role == UserRole.Owner))
            .Include(s => s.SubscriptionPlan)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(s => s.Status == status.Value);
        }

        var list = await query.OrderByDescending(s => s.CreatedAtUtc).ToListAsync(cancellationToken);
        return list.Select(MapSubscriptionDto).ToList();
    }

    public async Task<SuperAdminSubscriptionDto> ActivateSubscriptionAsync(
        Guid organizationId,
        ActivateSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var adminId = currentTenantService.RequireUserId();
        var plan = await dbContext.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Code == request.PlanCode.Trim(), cancellationToken)
            ?? throw new NotFoundException($"Plan '{request.PlanCode}' not found.");

        var sub = await LoadLatestOrganizationSubscriptionAsync(organizationId, cancellationToken);
        var now = DateTime.UtcNow;

        sub.SubscriptionPlanId = plan.Id;
        sub.SubscriptionPlan = plan;
        sub.BillingCycle = request.BillingCycle;
        sub.Status = SubscriptionStatus.Active;
        sub.StartDateUtc = now;
        sub.EndDateUtc = now.AddDays(request.DurationDays);
        sub.CancelledAtUtc = null;
        sub.AdminNotes = request.Notes?.Trim();
        sub.Organization.SubscriptionPlan = plan.Code;

        var pendingTxs = await dbContext.SubscriptionTransactions
            .IgnoreQueryFilters()
            .Where(t => t.OrganizationId == organizationId && t.Status == SubscriptionTransactionStatus.Pending)
            .ToListAsync(cancellationToken);

        foreach (var pending in pendingTxs)
        {
            pending.Status = SubscriptionTransactionStatus.Paid;
            pending.PaidAtUtc = now;
            pending.PaymentReference = request.PaymentReference?.Trim() ?? "ADMIN-ACTIVATED";
        }

        if (pendingTxs.Count == 0)
        {
            var amount = request.CustomAmountInr ??
                (request.BillingCycle == BillingCycle.Yearly ? plan.YearlyPriceInr : plan.MonthlyPriceInr);

            dbContext.SubscriptionTransactions.Add(new SubscriptionTransaction
            {
                OrganizationId = organizationId,
                OrganizationSubscriptionId = sub.Id,
                SubscriptionPlanId = plan.Id,
                BillingCycle = request.BillingCycle,
                AmountInr = amount,
                Status = SubscriptionTransactionStatus.Paid,
                InvoiceNumber = $"PGM-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                PaymentReference = request.PaymentReference?.Trim() ?? "ADMIN-MANUAL",
                PaymentMethod = "SuperAdminManual",
                PaidAtUtc = now,
                Notes = request.Notes?.Trim() ?? $"Manually activated {plan.Name} for {request.DurationDays} days."
            });
        }

        await auditLogService.LogAsync(
            organizationId,
            adminId,
            "SuperAdminActivatedSubscription",
            nameof(OrganizationSubscription),
            sub.Id,
            new { plan.Code, request.DurationDays },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        return MapSubscriptionDto(sub);
    }

    public async Task<SuperAdminSubscriptionDto> ExtendSubscriptionAsync(
        Guid organizationId,
        ExtendSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var adminId = currentTenantService.RequireUserId();
        var sub = await LoadLatestOrganizationSubscriptionAsync(organizationId, cancellationToken);
        var now = DateTime.UtcNow;

        if (sub.Status == SubscriptionStatus.Trial || (sub.Status == SubscriptionStatus.Expired && !sub.Transactions.Any(t => t.Status == SubscriptionTransactionStatus.Paid)))
        {
            var baseDate = sub.TrialEndsAtUtc.HasValue && sub.TrialEndsAtUtc.Value > now ? sub.TrialEndsAtUtc.Value : now;
            sub.TrialEndsAtUtc = baseDate.AddDays(request.AdditionalDays);
            sub.EndDateUtc = sub.TrialEndsAtUtc.Value;
            sub.Status = SubscriptionStatus.Trial;
        }
        else
        {
            var baseDate = sub.EndDateUtc > now ? sub.EndDateUtc : now;
            sub.EndDateUtc = baseDate.AddDays(request.AdditionalDays);
            sub.Status = SubscriptionStatus.Active;
        }

        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            sub.AdminNotes = request.Notes.Trim();
        }

        await auditLogService.LogAsync(
            organizationId,
            adminId,
            "SuperAdminExtendedSubscription",
            nameof(OrganizationSubscription),
            sub.Id,
            new { request.AdditionalDays, sub.EndDateUtc },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        return MapSubscriptionDto(sub);
    }

    public async Task<SuperAdminSubscriptionDto> UpdateSubscriptionStatusAsync(
        Guid organizationId,
        UpdateSubscriptionStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var adminId = currentTenantService.RequireUserId();
        var sub = await LoadLatestOrganizationSubscriptionAsync(organizationId, cancellationToken);

        sub.Status = request.Status;
        if (request.Status == SubscriptionStatus.Cancelled)
        {
            sub.CancelledAtUtc = DateTime.UtcNow;
        }
        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            sub.AdminNotes = request.Notes.Trim();
        }

        await auditLogService.LogAsync(
            organizationId,
            adminId,
            "SuperAdminChangedSubscriptionStatus",
            nameof(OrganizationSubscription),
            sub.Id,
            new { Status = request.Status.ToString() },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        return MapSubscriptionDto(sub);
    }

    public async Task<IReadOnlyList<SubscriptionPlanDto>> GetAllPlansAsync(CancellationToken cancellationToken = default)
    {
        var plans = await dbContext.SubscriptionPlans
            .AsNoTracking()
            .Include(p => p.Entitlements)
            .OrderBy(p => p.SortOrder)
            .ToListAsync(cancellationToken);

        return plans.Select(MapPlanDto).ToList();
    }

    public async Task<SubscriptionPlanDto> UpdatePlanAsync(
        Guid planId,
        UpdateSubscriptionPlanRequest request,
        CancellationToken cancellationToken = default)
    {
        var adminId = currentTenantService.RequireUserId();
        var adminOrgId = currentTenantService.OrganizationId ?? Guid.Empty;

        var plan = await dbContext.SubscriptionPlans
            .Include(p => p.Entitlements)
            .FirstOrDefaultAsync(p => p.Id == planId, cancellationToken)
            ?? throw new NotFoundException("Subscription plan not found.");

        plan.Name = request.Name.Trim();
        plan.Tagline = request.Tagline.Trim();
        plan.MonthlyPriceInr = request.MonthlyPriceInr;
        plan.YearlyPriceInr = request.YearlyPriceInr;
        plan.MaxProperties = request.MaxProperties;
        plan.DefaultTrialDays = request.DefaultTrialDays;
        plan.IsActive = request.IsActive;

        foreach (var item in request.Entitlements)
        {
            var entitlement = plan.Entitlements.FirstOrDefault(e =>
                string.Equals(e.FeatureKey, item.FeatureKey, StringComparison.OrdinalIgnoreCase));

            if (entitlement is not null)
            {
                entitlement.IsEnabled = item.IsEnabled;
                entitlement.UsageLimit = item.UsageLimit;
            }
        }

        await auditLogService.LogAsync(
            adminOrgId,
            adminId,
            "SuperAdminUpdatedPlan",
            nameof(SubscriptionPlan),
            plan.Id,
            new { plan.Code, plan.MonthlyPriceInr, plan.YearlyPriceInr, plan.MaxProperties },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        return MapPlanDto(plan);
    }

    public async Task<int> GetDefaultTrialDaysAsync(CancellationToken cancellationToken = default)
    {
        var setting = await dbContext.SystemSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == "DefaultTrialDays", cancellationToken);

        return int.TryParse(setting?.Value, out var days) ? days : 30;
    }

    public async Task UpdateDefaultTrialDaysAsync(
        UpdateTrialSettingRequest request,
        CancellationToken cancellationToken = default)
    {
        var setting = await dbContext.SystemSettings
            .FirstOrDefaultAsync(s => s.Key == "DefaultTrialDays", cancellationToken);

        if (setting is null)
        {
            dbContext.SystemSettings.Add(new SystemSetting
            {
                Key = "DefaultTrialDays",
                Value = request.DefaultTrialDays.ToString(),
                Description = "Default introductory free trial duration in days for new PG owners."
            });
        }
        else
        {
            setting.Value = request.DefaultTrialDays.ToString();
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SuperAdminTransactionDto>> GetTransactionsAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.SubscriptionTransactions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(t => t.OrganizationSubscription)
                .ThenInclude(s => s.Organization)
            .Include(t => t.SubscriptionPlan)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Select(t => new SuperAdminTransactionDto(
                t.Id,
                t.OrganizationId,
                t.OrganizationSubscription.Organization.Name,
                t.SubscriptionPlan.Name,
                t.BillingCycle.ToString(),
                t.AmountInr,
                t.Status.ToString(),
                t.InvoiceNumber,
                t.PaymentReference,
                t.PaymentMethod,
                t.PaidAtUtc,
                t.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    private async Task<OrganizationSubscription> LoadLatestOrganizationSubscriptionAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        return await dbContext.OrganizationSubscriptions
            .IgnoreQueryFilters()
            .Include(s => s.Organization)
                .ThenInclude(o => o.Users.Where(u => u.Role == UserRole.Owner))
            .Include(s => s.SubscriptionPlan)
            .Include(s => s.Transactions)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(s => s.OrganizationId == organizationId, cancellationToken)
            ?? throw new NotFoundException("Organization subscription not found.");
    }

    private static SuperAdminSubscriptionDto MapSubscriptionDto(OrganizationSubscription s)
    {
        var owner = s.Organization.Users.FirstOrDefault();
        return new SuperAdminSubscriptionDto(
            s.Id,
            s.OrganizationId,
            s.Organization.Name,
            owner?.Email ?? "—",
            s.SubscriptionPlan.Code,
            s.SubscriptionPlan.Name,
            s.Status.ToString(),
            s.BillingCycle.ToString(),
            s.StartDateUtc,
            s.EndDateUtc,
            s.TrialEndsAtUtc,
            s.IsTrialUsed,
            s.AdminNotes);
    }

    private static SubscriptionPlanDto MapPlanDto(SubscriptionPlan p) =>
        new(
            p.Id,
            p.Code,
            p.Name,
            p.Tagline,
            p.MonthlyPriceInr,
            p.YearlyPriceInr,
            p.MaxProperties,
            p.DefaultTrialDays,
            p.IsActive,
            p.Entitlements
                .OrderBy(e => e.Category)
                .ThenBy(e => e.DisplayName)
                .Select(e => new PlanEntitlementDto(e.FeatureKey, e.DisplayName, e.Category, e.IsEnabled, e.UsageLimit))
                .ToList());
}
