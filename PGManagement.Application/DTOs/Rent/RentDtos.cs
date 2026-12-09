using System.ComponentModel.DataAnnotations;
using PGManagement.Domain.Enums;

namespace PGManagement.Application.DTOs.Rent;

public sealed class GenerateMonthlyRentRequest
{
    public Guid? PropertyId { get; set; }

    [Range(2020, 2100)]
    public int BillingYear { get; set; }

    [Range(1, 12)]
    public int BillingMonth { get; set; }
}

public sealed record GenerateMonthlyRentResponse(
    int GeneratedCount,
    int AlreadyExistingCount);

public sealed class RecordRentPaymentRequest
{
    [Required]
    public Guid TenantId { get; set; }

    [Range(2020, 2100)]
    public int BillingYear { get; set; }

    [Range(1, 12)]
    public int BillingMonth { get; set; }

    [Range(1, 500_000)]
    public decimal Amount { get; set; }

    [Required]
    public DateOnly PaymentDate { get; set; }

    [EnumDataType(typeof(PaymentMethod))]
    public PaymentMethod PaymentMethod { get; set; }

    [StringLength(100)]
    public string? ReferenceNumber { get; set; }

    [StringLength(300)]
    public string? Notes { get; set; }
}

public sealed record RentRecordDto(
    Guid Id,
    Guid TenantId,
    string TenantName,
    string MobileNumber,
    Guid PropertyId,
    string PropertyName,
    string? RoomNumber,
    string? BedLabel,
    int BillingYear,
    int BillingMonth,
    decimal DueAmount,
    decimal PaidAmount,
    decimal OutstandingAmount,
    DateOnly DueDate,
    string Status,
    DateOnly? LastPaymentDate);

public sealed record RentPaymentDto(
    Guid Id,
    Guid RentRecordId,
    Guid TenantId,
    string TenantName,
    Guid PropertyId,
    string PropertyName,
    int BillingYear,
    int BillingMonth,
    decimal Amount,
    DateOnly PaymentDate,
    string PaymentMethod,
    string? ReferenceNumber,
    string? Notes,
    DateTime CreatedAtUtc);

public sealed record RentCollectionSummaryDto(
    int BillingYear,
    int BillingMonth,
    decimal TotalBilled,
    decimal TotalCollected,
    decimal TotalPending,
    int PaidCount,
    int PendingOrPartialCount);
