using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarpoolApi.Models;

public class Ride : BaseEntity
{
    public Guid UniversityId { get; set; }
    public Guid OriginStopPointId { get; set; }
    public Guid? DestinationStopPointId { get; set; }
    public Guid? DriverId { get; set; }
    public Guid? VehicleId { get; set; }

    [MaxLength(20)]
    public string Direction { get; set; } = string.Empty; // "ToUniversity"" pr "FromUniversity"

    public int MaxSeats { get; set; }
    public int CurrentSeats { get; set; }

    public RideStatus Status { get; set; }
    public DateTime StatusChangedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DriverArrivedAt { get; set; }

    public double? CurrentLatitude { get; set; }
    public double? CurrentLongitude { get; set; }
    public DateTime? LastLocationUpdate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalPrice { get; set; }

    [ForeignKey(nameof(OriginStopPointId))]
    [InverseProperty(nameof(StopPoint.OriginRides))]
    public StopPoint OriginStopPoint { get; set; } = null!;

    [ForeignKey(nameof(DestinationStopPointId))]
    [InverseProperty(nameof(StopPoint.DestinationRides))]
    public StopPoint? DestinationStopPoint { get; set; }

    [ForeignKey(nameof(DriverId))]
    public Driver? Driver { get; set; }

    [ForeignKey(nameof(VehicleId))]
    public Vehicle? Vehicle { get; set; }

    [ForeignKey(nameof(UniversityId))]
    public University University { get; set; } = null!;

    public ICollection<RidePassenger> RidePassengers { get; set; } = new List<RidePassenger>();
}