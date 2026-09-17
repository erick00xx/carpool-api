using System.ComponentModel.DataAnnotations;

namespace CarpoolApi.DTOs;

public class BecomeDriverDto
{
    [Required]
    [MaxLength(20)]
    public string Dni { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string PlateNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Brand { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Model { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string Color { get; set; } = string.Empty;
}

public class BecomeDriverResponseDto
{
    public Guid UserId { get; set; }
    public Guid DriverId { get; set; }
    public Guid VehicleId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string LicenseCategory { get; set; } = string.Empty;
    public string LicenseExpirationDate { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public string VehicleInfo { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
