using System.ComponentModel.DataAnnotations;

namespace CarpoolApi.DTOs;

public class AdminRegisterDriverDto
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
    [MaxLength(20)]
    public string Dni { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string LicenseNumber { get; set; } = string.Empty;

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

    public Guid? AgreementId { get; set; }
}

public class AdminDriverCredentialDto
{
    public Guid UserId { get; set; }
    public Guid DriverId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string Dni { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string TempPassword { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string VehiclePlate { get; set; } = string.Empty;
    public string VehicleInfo { get; set; } = string.Empty;
    public Guid? AgreementId { get; set; }
    public string? AgreementName { get; set; }
    public bool IsStudentDriver { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class DriverValidationErrorDto
{
    public int RowIndex { get; set; }
    public string? Dni { get; set; }
    public string? FullName { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
}

public class BulkDriverRegistrationResultDto
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalProcessed { get; set; }
    public int SuccessfulCount { get; set; }
    public int FailedCount { get; set; }
    public List<AdminDriverCredentialDto> Credentials { get; set; } = new List<AdminDriverCredentialDto>();
    public List<DriverValidationErrorDto> Errors { get; set; } = new List<DriverValidationErrorDto>();
}

public class DriverCredentialFilterDto
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SearchTerm { get; set; }
    public Guid? AgreementId { get; set; }
    public bool? IsStudentDriver { get; set; }
}
