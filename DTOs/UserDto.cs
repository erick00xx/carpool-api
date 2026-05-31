namespace CarpoolApi.DTOs;

public class UserDto
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsEmailVerified { get; set; }
    public bool IsDriver { get; set; }
    public string? PhoneNumber { get; set; }
    public Guid? UniversityId { get; set; }
}
