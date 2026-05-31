using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IUserService
{
    Task<PagedResult<IEnumerable<UserDto>>> GetUsersAsync(int pageNumber, int pageSize);
    Task<Result<UserDto>> GetUserByIdAsync(Guid id);
    Task<Result<UserDto>> CreateUserAsync(CreateUserDto createUserDto);
    Task<Result<UserDto>> UpdateUserAsync(Guid id, UpdateUserDto updateUserDto);
}
