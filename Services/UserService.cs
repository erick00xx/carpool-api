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

    public async Task<PagedResult<IEnumerable<UserDto>>> GetUsersAsync(
        int pageNumber, int pageSize, string? fullName = null, string? email = null)
    {
        var query = _context.Users
            .AsNoTracking()
            .Where(u => 
                (string.IsNullOrEmpty(fullName) || u.FirstName.ToLower().Contains(fullName.ToLower()) || u.LastName.ToLower().Contains(fullName.ToLower())) &&
                (string.IsNullOrEmpty(email) || u.Email.ToLower().Contains(email.ToLower()))
            );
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
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);
        
        if (user == null)
            return Result<UserDto>.Fail("User not found");

        return Result<UserDto>.Ok(MapToDto(user));
    }

    public async Task<Result<bool>> CreateUserAsync(CreateUserDto dto)
    {
        var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (existingUser != null)
            return Result<bool>.Fail("Email is already registered");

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

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> UpdateUserAsync(Guid id, UpdateUserDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
            return Result<bool>.Fail("User not found");

        if (dto.FirstName != null) user.FirstName = dto.FirstName;
        if (dto.LastName != null) user.LastName = dto.LastName;
        if (dto.PhoneNumber != null) user.PhoneNumber = dto.PhoneNumber;
        if (dto.UniversityId.HasValue) user.UniversityId = dto.UniversityId;

        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Result<bool>.Ok(true);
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
