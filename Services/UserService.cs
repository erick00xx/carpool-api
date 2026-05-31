using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Models;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class UserService : IUserService
{
    private readonly ApplicationDbContext _context;

    public UserService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<IEnumerable<UserDto>>> GetUsersAsync(int pageNumber, int pageSize)
    {
        var query = _context.Set<User>().AsNoTracking();
        var totalRecords = await query.CountAsync();
        
        var users = await query
            .OrderBy(u => u.FirstName)
                .ThenBy(u => u.LastName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(u => MapToDto(u))
            .ToListAsync();

        return PagedResult<IEnumerable<UserDto>>.Ok(users, pageNumber, pageSize, totalRecords);
    }

    public async Task<Result<UserDto>> GetUserByIdAsync(Guid id)
    {
        var user = await _context.Set<User>().AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        
        if (user == null)
            return Result<UserDto>.Fail("User not found");

        return Result<UserDto>.Ok(MapToDto(user));
    }

    public async Task<Result<UserDto>> CreateUserAsync(CreateUserDto dto)
    {
        var existingUser = await _context.Set<User>().FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (existingUser != null)
            return Result<UserDto>.Fail("Email is already registered");

        var user = new User
        {
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            PhoneNumber = dto.PhoneNumber,
            UniversityId = dto.UniversityId,
            IsActive = true
        };

        _context.Set<User>().Add(user);
        await _context.SaveChangesAsync();

        return Result<UserDto>.Ok(MapToDto(user));
    }

    public async Task<Result<UserDto>> UpdateUserAsync(Guid id, UpdateUserDto dto)
    {
        var user = await _context.Set<User>().FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
            return Result<UserDto>.Fail("User not found");

        if (dto.FirstName != null) user.FirstName = dto.FirstName;
        if (dto.LastName != null) user.LastName = dto.LastName;
        if (dto.PhoneNumber != null) user.PhoneNumber = dto.PhoneNumber;
        if (dto.UniversityId.HasValue) user.UniversityId = dto.UniversityId;

        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Result<UserDto>.Ok(MapToDto(user));
    }

    private static UserDto MapToDto(User user)
    {
        return new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            IsEmailVerified = user.IsEmailVerified,
            IsDriver = user.IsDriver,
            PhoneNumber = user.PhoneNumber,
            UniversityId = user.UniversityId
        };
    }
}
