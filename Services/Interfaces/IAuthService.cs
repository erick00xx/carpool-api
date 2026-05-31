using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IAuthService
{
    Task<Result<TokenResponseDto>> LoginAsync(LoginDto loginDto);
}
