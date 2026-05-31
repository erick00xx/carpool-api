using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace CarpoolApi.Services;

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;

    public AuthService(ApplicationDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    public async Task<Result<TokenResponseDto>> LoginAsync(LoginDto loginDto)
    {
        var user = await _context.Set<Models.User>().FirstOrDefaultAsync(u => u.Email == loginDto.Email);

        if (user == null)
        //MENSAHES DE ERROR EN ESPAÑOL
            return Result<TokenResponseDto>.Fail("Correo electrónico o contraseña inválidos.");

        bool isPasswordValid = BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash);

        if (!isPasswordValid)
            return Result<TokenResponseDto>.Fail("Correo electrónico o contraseña inválidos.");

        if (!user.IsActive)
            return Result<TokenResponseDto>.Fail("La cuenta de usuario está deshabilitada.");

        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!);
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (user.IsDriver)
        {
            claims.Add(new Claim(ClaimTypes.Role, "Driver"));
        }

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddDays(int.Parse(_configuration["Jwt:ExpireDays"] ?? "7")),
            Issuer = _configuration["Jwt:Issuer"],
            Audience = _configuration["Jwt:Audience"],
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        var tokenString = tokenHandler.WriteToken(token);

        return Result<TokenResponseDto>.Ok(new TokenResponseDto
        {
            Token = tokenString,
            Expiration = tokenDescriptor.Expires.Value
        });
    }
}
