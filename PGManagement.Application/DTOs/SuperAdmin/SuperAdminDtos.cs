using System.ComponentModel.DataAnnotations;
using PGManagement.Domain.Enums;

namespace PGManagement.Application.DTOs.SuperAdmin;

public sealed record SuperAdminOverviewDto(
    int TotalOrganizations,
    int TotalProperties,
    int TrialCount,
    int ActiveCount,
    int PaymentPendingCount,
    int ExpiredCount,
    int CancelledOrSuspendedCount,
    decimal TotalSubscriptionRevenueInr);

public sealed record SuperAdminOwnerDto(
    Guid OrganizationId,
    string OrganizationName,
    string OwnerName,
    string OwnerEmail,
    string OwnerPhone,
    int PropertyCount,
    string PlanCode,
    string PlanName,
    string SubscriptionStatus,
    DateTime EndDateUtc,
    DateTime? TrialEndsAtUtc,
    DateTime CreatedAtUtc);

public sealed record SuperAdminPropertyDto(
    Guid Id,
    Guid OrganizationId,
    string OrganizationName,
    string Name,
    string PropertyType,
    string City,
    string State,
    int TotalFloors,
    int RoomCount,
    bool IsActive);

public sealed record SuperAdminSubscriptionDto(
    Guid SubscriptionId,
    Guid OrganizationId,
    string OrganizationName,
    string OwnerEmail,
    string PlanCode,
    string PlanName,
    string Status,
    string BillingCycle,
    DateTime StartDateUtc,
    DateTime EndDateUtc,
    DateTime? TrialEndsAtUtc,
    bool IsTrialUsed,
    string? AdminNotes);

public sealed class ActivateSubscriptionRequest
{
    [Required, StringLength(40)]
    public string PlanCode { get; set; } = "Standard";

    [EnumDataType(typeof(BillingCycle))]
    public BillingCycle BillingCycle { get; set; } = BillingCycle.Monthly;

    [Range(1, 1095)]
    public int DurationDays { get; set; } = 30;

    [Range(0, 1_000_000)]
    public decimal? CustomAmountInr { get; set; }

    [StringLength(120)]
    public string? PaymentReference { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class ExtendSubscriptionRequest
{
    [Range(1, 365)]
    public int AdditionalDays { get; set; } = 15;

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class UpdateSubscriptionStatusRequest
{
    [EnumDataType(typeof(SubscriptionStatus))]
    public SubscriptionStatus Status { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class PlanEntitlementUpdateItem
{
    [Required, StringLength(80)]
    public string FeatureKey { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }
    public int? UsageLimit { get; set; }
}

public sealed class UpdateSubscriptionPlanRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Tagline { get; set; } = string.Empty;

    [Range(0, 100_000)]
    public decimal MonthlyPriceInr { get; set; }

    [Range(0, 1_000_000)]
    public decimal YearlyPriceInr { get; set; }

    [Range(0, 500)]
    public int MaxProperties { get; set; }

    [Range(0, 365)]
    public int DefaultTrialDays { get; set; } = 30;

    public bool IsActive { get; set; } = true;

    public IReadOnlyList<PlanEntitlementUpdateItem> Entitlements { get; set; } = [];
}

public sealed class UpdateTrialSettingRequest
{
    [Range(1, 365)]
    public int DefaultTrialDays { get; set; } = 30;
}

public sealed record SuperAdminTransactionDto(
    Guid Id,
    Guid OrganizationId,
    string OrganizationName,
    string PlanName,
    string BillingCycle,
    decimal AmountInr,
    string Status,
    string InvoiceNumber,
    string? PaymentReference,
    string PaymentMethod,
    DateTime? PaidAtUtc,
    DateTime CreatedAtUtc);
