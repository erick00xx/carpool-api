using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarpoolApi.Models;

public class CampusTrip : BaseEntity
{
    public Guid UniversityId { get; set; }
    public Guid? DriverUserId { get; set; }
    public Guid? VehicleId { get; set; }

    [MaxLength(20)]
    public string Direction { get; set; } = string.Empty; // "ToUniversity" | "FromUniversity"

    public CampusTripStatus Status { get; set; } = CampusTripStatus.Open;

    public int TotalSeats { get; set; } = 4;
    public int AvailableSeats { get; set; } = 4;

    public double? OriginLatitude { get; set; }
    public double? OriginLongitude { get; set; }

    [MaxLength(255)]
    public string? OriginReference { get; set; } // Ubicación del auto en el campus (ej: "Estacionamiento Puerta 2")

    public double? DestinationLatitude { get; set; }
    public double? DestinationLongitude { get; set; }

    [MaxLength(255)]
    public string? DestinationAddress { get; set; }

    [MaxLength(255)]
    public string? RouteNotes { get; set; }

    public double? CurrentLatitude { get; set; }
    public double? CurrentLongitude { get; set; }
    public DateTime? LastLocationUpdate { get; set; }

    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    [ForeignKey(nameof(UniversityId))]
    public University University { get; set; } = null!;

    [ForeignKey(nameof(DriverUserId))]
    public User? DriverUser { get; set; }

    [ForeignKey(nameof(VehicleId))]
    public Vehicle? Vehicle { get; set; }

    public ICollection<CampusTripPassenger> Passengers { get; set; } = new List<CampusTripPassenger>();
}
