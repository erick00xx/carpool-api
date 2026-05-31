using System.ComponentModel.DataAnnotations;

namespace CarpoolApi.Models;

public class University : BaseEntity
{
    public bool IsActive { get; set; } = true;

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    
    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<StopPoint> StopPoints { get; set; } = new List<StopPoint>();
    public ICollection<Ride> Rides { get; set; } = new List<Ride>();
}