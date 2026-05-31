using System.ComponentModel.DataAnnotations.Schema;

namespace CarpoolApi.Models;

public class RidePassenger : BaseEntity
{
    public Guid RideId { get; set; }
    public Guid UserId { get; set; }
    public RidePassengerStatus Status { get; set; }

    public DateTime JoinedAt { get; set; }

    [ForeignKey(nameof(RideId))]
    public Ride Ride { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;

}