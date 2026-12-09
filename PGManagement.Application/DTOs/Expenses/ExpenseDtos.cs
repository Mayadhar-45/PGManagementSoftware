using System.ComponentModel.DataAnnotations;
using PGManagement.Domain.Enums;

namespace PGManagement.Application.DTOs.Expenses;

public class CreateExpenseRequest
{
    [Required]
    public Guid PropertyId { get; set; }

    [EnumDataType(typeof(ExpenseCategory))]
    public ExpenseCategory Category { get; set; }

    [Range(1, 5_000_000)]
    public decimal Amount { get; set; }

    [Required]
    public DateOnly ExpenseDate { get; set; }

    [Required, StringLength(500, MinimumLength = 2)]
    public string Description { get; set; } = string.Empty;
}

public sealed class UpdateExpenseRequest : CreateExpenseRequest;

public sealed record ExpenseDto(
    Guid Id,
    Guid PropertyId,
    string PropertyName,
    string Category,
    decimal Amount,
    DateOnly ExpenseDate,
    string Description,
    DateTime CreatedAtUtc);
