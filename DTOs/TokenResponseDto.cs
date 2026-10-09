namespace CarpoolApi.DTOs;

public class TokenResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime Expiration { get; set; }
    public bool IsProfileComplete { get; set; }
    public bool IsNewUser { get; set; }
}

public class ResetPasswordResponseDto{
    public string Url { get; set; } = string.Empty;
    public string? Token { get; set; }
}
