using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Extensions;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Application.DTOs.Subscriptions;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Enums;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services;

public sealed class SubscriptionService(
    IApplicationDbContext dbContext,
    ICurrentTenantService currentTenantService,
    IFeatureEntitlementService entitlementService,
    IAuditLogService auditLogService) : ISubscriptionService
{
    public async Task<IReadOnlyList<SubscriptionPlanDto>> GetAvailablePlansAsync(
        CancellationToken cancellationToken = default)
    {
        var trialSetting = await dbContext.SystemSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == "DefaultTrialDays", cancellationToken);

        var globalTrialDays = int.TryParse(trialSetting?.Value, out var parsed) ? parsed : 30;

        var plans = await dbContext.SubscriptionPlans
            .AsNoTracking()
            .Where(p => p.IsActive)
            .Include(p => p.Entitlements)
            .OrderBy(p => p.SortOrder)
            .ToListAsync(cancellationToken);

        return plans.Select(p => new SubscriptionPlanDto(
            p.Id,
            p.Code,
            p.Name,
            p.Tagline,
            p.MonthlyPriceInr,
            p.YearlyPriceInr,
            p.MaxProperties,
            p.DefaultTrialDays > 0 ? p.DefaultTrialDays : globalTrialDays,
            p.IsActive,
            p.Entitlements
                .OrderBy(e => e.Category)
                .ThenBy(e => e.DisplayName)
                .Select(e => new PlanEntitlementDto(
                    e.FeatureKey,
                    e.DisplayName,
                    e.Category,
                    e.IsEnabled,
                    e.UsageLimit))
                .ToList()))
            .ToList();
    }

    public Task<CurrentSubscriptionDto> GetCurrentAsync(CancellationToken cancellationToken = default) =>
        entitlementService.GetCurrentContextAsync(cancellationToken);

    public async Task<IReadOnlyList<SubscriptionTransactionDto>> GetTransactionsAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.SubscriptionTransactions
            .AsNoTracking()
            .Include(t => t.SubscriptionPlan)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Select(t => new SubscriptionTransactionDto(
                t.Id,
                t.SubscriptionPlan.Name,
                t.BillingCycle.ToString(),
                t.AmountInr,
                t.Status.ToString(),
                t.InvoiceNumber,
                t.PaymentReference,
                t.PaymentMethod,
                t.PaidAtUtc,
                t.CreatedAtUtc,
                t.Notes))
            .ToListAsync(cancellationToken);
    }

    public async Task<SubscriptionTransactionDto> RequestUpgradeAsync(
        ChangePlanRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var targetPlan = await dbContext.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Code == request.PlanCode.Trim() && p.IsActive, cancellationToken)
            ?? throw new NotFoundException($"Subscription plan '{request.PlanCode}' was not found.");

        var currentSub = await dbContext.OrganizationSubscriptions
            .Include(s => s.SubscriptionPlan)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(s => s.OrganizationId == orgId, cancellationToken)
            ?? throw new NotFoundException("Subscription record not found.");

        if (targetPlan.SortOrder < currentSub.SubscriptionPlan.SortOrder)
        {
            throw new BadRequestException("Downgrades require contacting Super Admin support so property/staff limits are reviewed.");
        }

        var amount = request.BillingCycle == BillingCycle.Yearly
            ? targetPlan.YearlyPriceInr
            : targetPlan.MonthlyPriceInr;

        // During an active trial, switching plans before billing can be pending manual activation without breaking the trial
        if (currentSub.Status != SubscriptionStatus.Trial)
        {
            currentSub.Status = SubscriptionStatus.PaymentPending;
        }

        var tx = new SubscriptionTransaction
        {
            OrganizationId = orgId,
            OrganizationSubscriptionId = currentSub.Id,
            SubscriptionPlanId = targetPlan.Id,
            BillingCycle = request.BillingCycle,
            AmountInr = amount,
            Status = SubscriptionTransactionStatus.Pending,
            InvoiceNumber = GenerateInvoiceNumber(),
            PaymentMethod = "ManualActivationRequest",
            Notes = $"Upgrade requested from {currentSub.SubscriptionPlan.Name} to {targetPlan.Name} ({request.BillingCycle}). Awaiting Super Admin activation."
        };

        dbContext.SubscriptionTransactions.Add(tx);

        await auditLogService.LogAsync(
            orgId,
            userId,
            "SubscriptionUpgradeRequested",
            nameof(SubscriptionTransaction),
            tx.Id,
            new { targetPlan.Code, BillingCycle = request.BillingCycle.ToString(), amount },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new SubscriptionTransactionDto(
            tx.Id,
            targetPlan.Name,
            tx.BillingCycle.ToString(),
            tx.AmountInr,
            tx.Status.ToString(),
            tx.InvoiceNumber,
            tx.PaymentReference,
            tx.PaymentMethod,
            tx.PaidAtUtc,
            tx.CreatedAtUtc,
            tx.Notes);
    }

    public async Task<SubscriptionTransactionDto> RequestRenewalAsync(
        RenewSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var currentSub = await dbContext.OrganizationSubscriptions
            .Include(s => s.SubscriptionPlan)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(s => s.OrganizationId == orgId, cancellationToken)
            ?? throw new NotFoundException("Subscription record not found.");

        var amount = request.BillingCycle == BillingCycle.Yearly
            ? currentSub.SubscriptionPlan.YearlyPriceInr
            : currentSub.SubscriptionPlan.MonthlyPriceInr;

        if (currentSub.Status != SubscriptionStatus.Trial)
        {
            currentSub.Status = SubscriptionStatus.PaymentPending;
        }

        var tx = new SubscriptionTransaction
        {
            OrganizationId = orgId,
            OrganizationSubscriptionId = currentSub.Id,
            SubscriptionPlanId = currentSub.SubscriptionPlanId,
            BillingCycle = request.BillingCycle,
            AmountInr = amount,
            Status = SubscriptionTransactionStatus.Pending,
            InvoiceNumber = GenerateInvoiceNumber(),
            PaymentMethod = "ManualRenewalRequest",
            Notes = $"Renewal requested for {currentSub.SubscriptionPlan.Name} ({request.BillingCycle}). Awaiting Super Admin activation."
        };

        dbContext.SubscriptionTransactions.Add(tx);

        await auditLogService.LogAsync(
            orgId,
            userId,
            "SubscriptionRenewalRequested",
            nameof(SubscriptionTransaction),
            tx.Id,
            new { currentSub.SubscriptionPlan.Code, BillingCycle = request.BillingCycle.ToString(), amount },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new SubscriptionTransactionDto(
            tx.Id,
            currentSub.SubscriptionPlan.Name,
            tx.BillingCycle.ToString(),
            tx.AmountInr,
            tx.Status.ToString(),
            tx.InvoiceNumber,
            tx.PaymentReference,
            tx.PaymentMethod,
            tx.PaidAtUtc,
            tx.CreatedAtUtc,
            tx.Notes);
    }

    private static string GenerateInvoiceNumber() =>
        $"PGM-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
}
