using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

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
        var user = await _context.Set<Models.User>().FirstOrDefaultAsync(u => (u.Email != null && u.Email == loginDto.Email) || (u.Dni != null && u.Dni == loginDto.Email));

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
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim("FirstName", user.FirstName),
            new Claim("LastName", user.LastName),
            new Claim("UniversityId", user.UniversityId?.ToString() ?? string.Empty),
            new Claim("UniversityEmail", user.UniversityEmail ?? string.Empty)
        };

        if (user.IsAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, "Admin"));
        }

        if (user.IsDriver)
        {
            claims.Add(new Claim(ClaimTypes.Role, "Driver"));
        }

        if (user.IsBusDriver)
        {
            claims.Add(new Claim(ClaimTypes.Role, "BusDriver"));
        }

        claims.Add(new Claim("IsAdmin", user.IsAdmin.ToString().ToLower()));
        claims.Add(new Claim("IsDriver", user.IsDriver.ToString().ToLower()));
        claims.Add(new Claim("IsBusDriver", user.IsBusDriver.ToString().ToLower()));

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

    public async Task<Result<ResetPasswordResponseDto>> RequestPasswordResetAsync(string email, string? requestIp = null)
    {
        var user = await _context.Set<Models.User>().FirstOrDefaultAsync(u => u.Email == email);

        // Always return success to avoid leaking which emails exist
        if (user == null)
            return Result<ResetPasswordResponseDto>.Ok(new ResetPasswordResponseDto { Url = string.Empty, Token = null });

        // Generate a secure random token
        var tokenBytes = new byte[32];
        RandomNumberGenerator.Fill(tokenBytes);
        var token = WebEncoders.Base64UrlEncode(tokenBytes);

        // Hash the token before storing
        using var sha = SHA256.Create();
        var tokenHashBytes = sha.ComputeHash(Encoding.UTF8.GetBytes(token));
        var tokenHash = Convert.ToHexString(tokenHashBytes);

        var expiresAt = DateTime.UtcNow.AddHours(1);

        var reset = new Models.PasswordResetToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = tokenHash,
            ExpiresAt = expiresAt,
            CreatedAt = DateTime.UtcNow,
            RequestIp = requestIp
        };

        _context.PasswordResetTokens.Add(reset);
        await _context.SaveChangesAsync();

        // In production you'd send the token via email. For development, optionally return the token.
        var env = _configuration["ASPNETCORE_ENVIRONMENT"] ?? "Production";
        if (env.Equals("Development", StringComparison.OrdinalIgnoreCase))
        {
            var resetUrl = "https://yourfrontend.com/reset-password?token=" + token;
            return Result<ResetPasswordResponseDto>.Ok(new ResetPasswordResponseDto { Url = resetUrl, Token = token });
        }

        return Result<ResetPasswordResponseDto>.Ok(new ResetPasswordResponseDto { Url = string.Empty, Token = null });
    }

    public async Task<Result<bool>> ResetPasswordAsync(string token, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(newPassword))
            return Result<bool>.Fail("Token o contraseña inválidos.");

        // Hash incoming token
        using var sha = SHA256.Create();
        var tokenHashBytes = sha.ComputeHash(Encoding.UTF8.GetBytes(token));
        var tokenHash = Convert.ToHexString(tokenHashBytes);

        var reset = await _context.PasswordResetTokens.Include(p => p.User)
            .FirstOrDefaultAsync(p => p.TokenHash == tokenHash);

        if (reset == null)
            return Result<bool>.Fail("Token inválido o expirado.", StatusCodes.Status400BadRequest);

        if (reset.UsedAt.HasValue)
            return Result<bool>.Fail("El token ya fue usado.", StatusCodes.Status400BadRequest);

        if (reset.ExpiresAt < DateTime.UtcNow)
            return Result<bool>.Fail("El token ha expirado.", StatusCodes.Status400BadRequest);

        var user = reset.User;
        if (user == null)
            return Result<bool>.Fail("Usuario no encontrado.", StatusCodes.Status400BadRequest);

        // Update password
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        reset.UsedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Result<bool>.Ok(true);
    }
}
