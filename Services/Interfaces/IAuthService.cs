using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IAuthService
{
    Task<Result<TokenResponseDto>> LoginAsync(LoginDto loginDto);
    Task<Result<TokenResponseDto>> GoogleLoginAsync(GoogleLoginDto dto);
    Task<Result<ResetPasswordResponseDto>> RequestPasswordResetAsync(string email, string? requestIp = null);
    Task<Result<bool>> ResetPasswordAsync(string token, string newPassword);
}