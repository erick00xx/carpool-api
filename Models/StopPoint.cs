using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarpoolApi.Models;

public class StopPoint : BaseEntity
{
    public Guid? UniversityId { get; set; } // Si no es nulo, pertenece a una universidad, si lo es, es paradero externo.
    public bool IsActive { get; set; } = true;
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; }
    [MaxLength(255)]
    public string Address { get; set; } = string.Empty;
    public bool IsPickupPoint { get; set; }
    public bool IsDropoffPoint { get; set; }

    [ForeignKey(nameof(UniversityId))]
    public University? University { get; set; }

    [InverseProperty(nameof(Ride.OriginStopPoint))]
    public ICollection<Ride> OriginRides { get; set; } = new List<Ride>();

    [InverseProperty(nameof(Ride.DestinationStopPoint))]
    public ICollection<Ride> DestinationRides { get; set; } = new List<Ride>();

}