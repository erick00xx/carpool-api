using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarpoolApi.Models;

public class User : BaseEntity
{
    public Guid? UniversityId { get; set; }
    public bool IsActive { get; set; } = true;
    
    [MaxLength(50)]
    public string FirstName { get; set; } = string.Empty;
    
    [MaxLength(50)]
    public string LastName { get; set; } = string.Empty;
    
    [MaxLength(100)]
    public string Email { get; set; } = string.Empty;
    public bool IsEmailVerified { get; set; }

    [MaxLength(255)]
    public string? PasswordHash { get; set; }
    public bool IsDriver { get; set; }
    public bool IsAdmin { get; set; } = false;
    public bool IsBusDriver { get; set; } = false;

    [MaxLength(20)]
    public string? Dni { get; set; }

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [MaxLength(50)]
    public string? GoogleId { get; set; }

    [MaxLength(20)]
    public string AuthProvider { get; set; } = "Local";

    [MaxLength(500)]
    public string? ProfilePictureUrl { get; set; }

    public DateTime? LastLoginAt { get; set; }

    [NotMapped]
    public bool IsProfileComplete => !string.IsNullOrWhiteSpace(Dni) && UniversityId.HasValue;

    [ForeignKey(nameof(UniversityId))]
    public University? University { get; set; }

    public ICollection<Driver> Drivers { get; set; } = new List<Driver>();
    public ICollection<RidePassenger> RidePassengers { get; set; } = new List<RidePassenger>();
}
