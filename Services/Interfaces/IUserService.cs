using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IUserService
{
    Task<PagedResult<IEnumerable<UsersDto>>> GetUsersAsync(int pageNumber, int pageSize, string? fullName = null, string? email = null);
    Task<Result<UserDto>> GetUserByIdAsync(Guid id);
    Task<Result<bool>> CreateUserAsync(CreateUserDto createUserDto);
    Task<Result<bool>> UpdateUserAsync(Guid id, UpdateUserDto updateUserDto);
    Task<Result<bool>> DeleteUserAsync(Guid id);
    Task<Result<BecomeDriverResponseDto>> BecomeDriverAsync(Guid userId, BecomeDriverDto dto);
    Task<Result<string>> UpdateProfilePictureAsync(Guid userId, IFormFile file);
    Task<Result<bool>> RemoveProfilePictureAsync(Guid userId);
}
