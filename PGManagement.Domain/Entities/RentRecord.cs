using PGManagement.Domain.Common;
using PGManagement.Domain.Enums;

namespace PGManagement.Domain.Entities;

public class RentRecord : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid PropertyId { get; set; }
    public Guid TenantId { get; set; }

    public int BillingYear { get; set; }
    public int BillingMonth { get; set; }
    public decimal DueAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public DateOnly DueDate { get; set; }
    public RentPaymentStatus Status { get; set; } = RentPaymentStatus.Pending;

    public Property Property { get; set; } = null!;
    public Tenant Tenant { get; set; } = null!;
    public ICollection<RentPayment> Payments { get; set; } = [];
}
