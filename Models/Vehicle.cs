using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarpoolApi.Models;

public class Vehicle : BaseEntity
{
    public Guid DriverId { get; set; }
    public bool IsActive { get; set; } = true;

    [MaxLength(10)]
    public string PlateNumber { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Brand { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Model { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Color { get; set; } = string.Empty;

    [ForeignKey(nameof(DriverId))]
    public Driver Driver { get; set; } = null!;

    public ICollection<Ride> Rides { get; set; } = new List<Ride>();
}