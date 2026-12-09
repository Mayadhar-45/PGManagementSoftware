using PGManagement.Domain.Common;
using PGManagement.Domain.Enums;

namespace PGManagement.Domain.Entities;

public class Expense : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid PropertyId { get; set; }

    public ExpenseCategory Category { get; set; }
    public decimal Amount { get; set; }
    public DateOnly ExpenseDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid RecordedByUserId { get; set; }

    public Property Property { get; set; } = null!;
}
