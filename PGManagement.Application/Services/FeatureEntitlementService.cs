using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Extensions;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Application.DTOs.Subscriptions;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Enums;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services;

public sealed class FeatureEntitlementService(
    IApplicationDbContext dbContext,
    ICurrentTenantService currentTenantService) : IFeatureEntitlementService
{
    public async Task<CurrentSubscriptionDto> GetCurrentContextAsync(CancellationToken cancellationToken = default)
    {
        var orgId = currentTenantService.RequireOrganizationId();
        var sub = await LoadAndSyncSubscriptionAsync(orgId, cancellationToken);

        var now = DateTime.UtcNow;
        var isTrialActive = sub.Status == SubscriptionStatus.Trial && sub.TrialEndsAtUtc.HasValue && sub.TrialEndsAtUtc.Value > now;
        var remainingTrialDays = sub.TrialEndsAtUtc.HasValue && sub.TrialEndsAtUtc.Value > now
            ? (int)Math.Ceiling((sub.TrialEndsAtUtc.Value - now).TotalDays)
            : 0;

        var isWritable = sub.Status is SubscriptionStatus.Trial or SubscriptionStatus.Active
            || (sub.Status == SubscriptionStatus.PaymentPending && isTrialActive);

        var features = sub.SubscriptionPlan.Entitlements
            .ToDictionary(e => e.FeatureKey, e => e.IsEnabled, StringComparer.OrdinalIgnoreCase);

        var limits = sub.SubscriptionPlan.Entitlements
            .ToDictionary(e => e.FeatureKey, e => e.UsageLimit, StringComparer.OrdinalIgnoreCase);

        return new CurrentSubscriptionDto(
            sub.Id,
            sub.SubscriptionPlan.Code,
            sub.SubscriptionPlan.Name,
            sub.Status.ToString(),
            sub.BillingCycle.ToString(),
            sub.SubscriptionPlan.MonthlyPriceInr,
            sub.SubscriptionPlan.YearlyPriceInr,
            sub.StartDateUtc,
            sub.EndDateUtc,
            sub.TrialEndsAtUtc,
            remainingTrialDays,
            isTrialActive,
            isWritable,
            sub.SubscriptionPlan.MaxProperties,
            features,
            limits);
    }

    public async Task EnsureWritableSubscriptionAsync(CancellationToken cancellationToken = default)
    {
        var ctx = await GetCurrentContextAsync(cancellationToken);
        if (!ctx.IsWritable)
        {
            throw new ForbiddenException(
                $"Your {ctx.PlanName} subscription is currently {ctx.Status}. All existing data is safely preserved—please renew your subscription to perform this action.");
        }
    }

    public async Task EnsureFeatureAsync(string featureKey, CancellationToken cancellationToken = default)
    {
        var ctx = await GetCurrentContextAsync(cancellationToken);
        if (!ctx.IsWritable)
        {
            throw new ForbiddenException(
                $"Your subscription is {ctx.Status}. Please renew or upgrade your plan to access this feature.");
        }

        if (ctx.Features.TryGetValue(featureKey, out var enabled) && enabled)
        {
            return;
        }

        var requiredPlanName = await dbContext.SubscriptionPlans
            .AsNoTracking()
            .Where(p => p.IsActive && p.Entitlements.Any(e => e.FeatureKey == featureKey && e.IsEnabled))
            .OrderBy(p => p.SortOrder)
            .Select(p => p.Name)
            .FirstOrDefaultAsync(cancellationToken);

        var message = requiredPlanName is not null
            ? $"This feature is available on the {requiredPlanName} plan or higher. Upgrade in Subscription settings."
            : "This feature is not enabled in your current subscription plan.";

        throw new ForbiddenException(message);
    }

    public async Task EnsureCanAddPropertyAsync(CancellationToken cancellationToken = default)
    {
        var ctx = await GetCurrentContextAsync(cancellationToken);
        if (!ctx.IsWritable)
        {
            throw new ForbiddenException(
                $"Your subscription is {ctx.Status}. Renew your plan to add properties.");
        }

        var currentCount = await dbContext.Properties.CountAsync(cancellationToken);
        if (currentCount == 0)
        {
            return;
        }

        if (ctx.MaxProperties > 0 && currentCount >= ctx.MaxProperties)
        {
            throw new ForbiddenException(
                $"Your {ctx.PlanName} plan allows up to {ctx.MaxProperties} PG propert{(ctx.MaxProperties == 1 ? "y" : "ies")}. Upgrade to Premium to manage multiple PG properties.");
        }
    }

    private async Task<OrganizationSubscription> LoadAndSyncSubscriptionAsync(
        Guid orgId,
        CancellationToken cancellationToken)
    {
        var sub = await dbContext.OrganizationSubscriptions
            .Include(s => s.SubscriptionPlan)
                .ThenInclude(p => p.Entitlements)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(s => s.OrganizationId == orgId, cancellationToken);

        if (sub is null)
        {
            throw new ForbiddenException("No active subscription found for your organization.");
        }

        var now = DateTime.UtcNow;
        var changed = false;

        if (sub.Status == SubscriptionStatus.Trial && sub.TrialEndsAtUtc.HasValue)
        {
            if (sub.TrialEndsAtUtc.Value <= now)
            {
                sub.Status = SubscriptionStatus.Expired;
                changed = true;
                await EnsureReminderAsync(
                    orgId,
                    NotificationType.TrialExpired,
                    $"trial-expired-{sub.Id}",
                    "30-Day Free Trial Expired",
                    "Your free trial has ended. Your data is safely preserved—renew a plan to continue managing your PG.",
                    cancellationToken);
            }
            else
            {
                var daysLeft = (int)Math.Ceiling((sub.TrialEndsAtUtc.Value - now).TotalDays);
                if (daysLeft <= 3)
                {
                    changed |= await EnsureReminderAsync(
                        orgId,
                        NotificationType.Trial3Days,
                        $"trial-3d-{sub.Id}",
                        "Trial Ending in 3 Days",
                        $"Your {sub.SubscriptionPlan.Name} free trial expires in {daysLeft} day(s). Upgrade now to avoid interruption.",
                        cancellationToken);
                }
                else if (daysLeft <= 7)
                {
                    changed |= await EnsureReminderAsync(
                        orgId,
                        NotificationType.Trial7Days,
                        $"trial-7d-{sub.Id}",
                        "Trial Ending Soon",
                        $"Your {sub.SubscriptionPlan.Name} free trial expires in {daysLeft} days.",
                        cancellationToken);
                }
            }
        }
        else if (sub.Status == SubscriptionStatus.Active && sub.EndDateUtc <= now)
        {
            sub.Status = SubscriptionStatus.Expired;
            changed = true;
            await EnsureReminderAsync(
                orgId,
                NotificationType.SubscriptionExpiring,
                $"sub-expired-{sub.Id}-{sub.EndDateUtc:yyyyMMdd}",
                "Subscription Expired",
                $"Your {sub.SubscriptionPlan.Name} subscription expired on {sub.EndDateUtc:dd MMM yyyy}. Renew to restore full access.",
                cancellationToken);
        }

        if (changed)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return sub;
    }

    private async Task<bool> EnsureReminderAsync(
        Guid orgId,
        NotificationType type,
        string dedupKey,
        string title,
        string message,
        CancellationToken cancellationToken)
    {
        var exists = await dbContext.OwnerNotifications
            .AnyAsync(n => n.OrganizationId == orgId && n.DeduplicationKey == dedupKey, cancellationToken);

        if (exists)
        {
            return false;
        }

        dbContext.OwnerNotifications.Add(new OwnerNotification
        {
            OrganizationId = orgId,
            NotificationType = type,
            DeduplicationKey = dedupKey,
            Title = title,
            Message = message,
            IsRead = false
        });

        return true;
    }
}
