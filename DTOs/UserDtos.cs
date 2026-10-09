using System.ComponentModel.DataAnnotations;

namespace CarpoolApi.DTOs;

public class CreateUserDto
{
    [Required]
    [MaxLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(100)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Dni { get; set; }

    public string? PhoneNumber { get; set; }
    public Guid? UniversityId { get; set; }
    public string? ProfilePictureUrl { get; set; }
}
public class UsersDto
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsEmailVerified { get; set; }
    public bool IsDriver { get; set; }
    public bool IsAdmin { get; set; }
    public bool IsBusDriver { get; set; }
    public bool IsInternalDriver { get; set; }
    public bool IsExternalDriver { get; set; }
    public List<string> Roles { get; set; } = new();
    public string? Dni { get; set; }
    public string? PhoneNumber { get; set; }
    public string AuthProvider { get; set; } = "Local";
    public string? ProfilePictureUrl { get; set; }
    public bool IsProfileComplete { get; set; }
    public Guid? UniversityId { get; set; }
    public string UniversityName { get; set; } = string.Empty;
}

public class UserDto
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsEmailVerified { get; set; }
    public bool IsDriver { get; set; }
    public bool IsAdmin { get; set; }
    public bool IsBusDriver { get; set; }
    public bool IsInternalDriver { get; set; }
    public bool IsExternalDriver { get; set; }
    public List<string> Roles { get; set; } = new();
    public string? Dni { get; set; }
    public string? PhoneNumber { get; set; }
    public string AuthProvider { get; set; } = "Local";
    public string? ProfilePictureUrl { get; set; }
    public bool IsProfileComplete { get; set; }
    public Guid? UniversityId { get; set; }
    public string UniversityName { get; set; } = string.Empty;
    public DriverDto? Driver { get; set; }
    public VehicleDto? Vehicle { get; set; }
}

public class DriverDto
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
    public string LicenseNumber { get; set; } = string.Empty;

}
public class VehicleDto
{
    public Guid Id { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
}