using PGManagement.Domain.Common;
using PGManagement.Domain.Enums;

namespace PGManagement.Domain.Entities;

public class Room : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid PropertyId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string Floor { get; set; } = string.Empty;
    public int TotalBeds { get; set; }
    public decimal MonthlyRentPerBed { get; set; }
    public RoomStatus Status { get; set; } = RoomStatus.Available;

    public Property Property { get; set; } = null!;
    public ICollection<Bed> Beds { get; set; } = [];
}
