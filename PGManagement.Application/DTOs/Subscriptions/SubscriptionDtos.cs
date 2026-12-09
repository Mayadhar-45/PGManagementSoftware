using System.ComponentModel.DataAnnotations;
using PGManagement.Domain.Enums;

namespace PGManagement.Application.DTOs.Subscriptions;

public sealed record PlanEntitlementDto(
    string FeatureKey,
    string DisplayName,
    string Category,
    bool IsEnabled,
    int? UsageLimit);

public sealed record SubscriptionPlanDto(
    Guid Id,
    string Code,
    string Name,
    string Tagline,
    decimal MonthlyPriceInr,
    decimal YearlyPriceInr,
    int MaxProperties,
    int DefaultTrialDays,
    bool IsActive,
    IReadOnlyList<PlanEntitlementDto> Entitlements);

public sealed record CurrentSubscriptionDto(
    Guid SubscriptionId,
    string PlanCode,
    string PlanName,
    string Status,
    string BillingCycle,
    decimal MonthlyPriceInr,
    decimal YearlyPriceInr,
    DateTime StartDateUtc,
    DateTime EndDateUtc,
    DateTime? TrialEndsAtUtc,
    int RemainingTrialDays,
    bool IsTrialActive,
    bool IsWritable,
    int MaxProperties,
    IReadOnlyDictionary<string, bool> Features,
    IReadOnlyDictionary<string, int?> FeatureLimits);

public sealed record SubscriptionTransactionDto(
    Guid Id,
    string PlanName,
    string BillingCycle,
    decimal AmountInr,
    string Status,
    string InvoiceNumber,
    string? PaymentReference,
    string PaymentMethod,
    DateTime? PaidAtUtc,
    DateTime CreatedAtUtc,
    string? Notes);

public sealed class ChangePlanRequest
{
    [Required, StringLength(40)]
    public string PlanCode { get; set; } = string.Empty;

    [EnumDataType(typeof(BillingCycle))]
    public BillingCycle BillingCycle { get; set; } = BillingCycle.Monthly;
}

public sealed class RenewSubscriptionRequest
{
    [EnumDataType(typeof(BillingCycle))]
    public BillingCycle BillingCycle { get; set; } = BillingCycle.Monthly;
}

public sealed record OwnerNotificationDto(
    Guid Id,
    string NotificationType,
    string Title,
    string Message,
    bool IsRead,
    DateTime CreatedAtUtc);
