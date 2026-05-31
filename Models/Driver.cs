using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarpoolApi.Models;

public class Driver : BaseEntity    
{
    public Guid UserId { get; set; }
    public bool IsActive { get; set; } = true;

    [MaxLength(20)]
    public string LicenseNumber { get; set; } = string.Empty;

    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;

    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<Ride> Rides { get; set; } = new List<Ride>();
}