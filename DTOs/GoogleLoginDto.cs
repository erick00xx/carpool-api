using System.ComponentModel.DataAnnotations;

namespace CarpoolApi.DTOs;

public class GoogleLoginDto
{
    [Required]
    public string IdToken { get; set; } = string.Empty;
}
