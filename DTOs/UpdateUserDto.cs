using System.ComponentModel.DataAnnotations;

namespace CarpoolApi.DTOs;

public class UpdateUserDto
{
    [MaxLength(50)]
    public string? FirstName { get; set; }

    [MaxLength(50)]
    public string? LastName { get; set; }

    public string? PhoneNumber { get; set; }
    
    [MaxLength(20)]
    public string? Dni { get; set; }

    [MaxLength(500)]
    public string? ProfilePictureUrl { get; set; }

    public Guid? UniversityId { get; set; }
}
