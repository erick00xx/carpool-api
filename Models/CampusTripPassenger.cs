using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarpoolApi.Models;

public class CampusTripPassenger : BaseEntity
{
    public Guid? CampusTripId { get; set; }
    public Guid UniversityId { get; set; }
    public Guid PassengerUserId { get; set; }

    [MaxLength(20)]
    public string Direction { get; set; } = string.Empty; // "ToUniversity" | "FromUniversity"

    public CampusTripPassengerStatus Status { get; set; } = CampusTripPassengerStatus.Waiting;

    public double Latitude { get; set; }
    public double Longitude { get; set; }

    [MaxLength(255)]
    public string? PickupReference { get; set; }

    [MaxLength(255)]
    public string? DropoffReference { get; set; }

    public DateTime? JoinedAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    [MaxLength(255)]
    public string? CancellationReason { get; set; }

    [ForeignKey(nameof(CampusTripId))]
    public CampusTrip? CampusTrip { get; set; }

    [ForeignKey(nameof(PassengerUserId))]
    public User PassengerUser { get; set; } = null!;

    [ForeignKey(nameof(UniversityId))]
    public University University { get; set; } = null!;
}
