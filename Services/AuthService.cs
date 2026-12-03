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
using Google.Apis.Auth;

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
        var input = loginDto.Email?.Trim() ?? string.Empty;
        var user = await _context.Set<Models.User>()
            .Include(u => u.Drivers)
            .FirstOrDefaultAsync(u => (u.Email != null && u.Email.ToLower() == input.ToLower()) || (u.Dni != null && u.Dni == input));

        if (user == null)
            return Result<TokenResponseDto>.Fail("Correo electrónico o contraseña inválidos.");

        if (string.IsNullOrEmpty(user.PasswordHash))
            return Result<TokenResponseDto>.Fail("Esta cuenta fue creada sin contraseña y registrada mediante Google. Por favor inicia sesión con el botón de Google.");

        bool isPasswordValid = BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash);

        if (!isPasswordValid)
            return Result<TokenResponseDto>.Fail("Correo electrónico o contraseña inválidos.");

        if (!user.IsActive)
            return Result<TokenResponseDto>.Fail("La cuenta de usuario está deshabilitada.");

        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Result<TokenResponseDto>.Ok(GenerateTokenResponse(user, false));
    }

    public async Task<Result<TokenResponseDto>> GoogleLoginAsync(GoogleLoginDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.IdToken))
            return Result<TokenResponseDto>.Fail("Token de Google no proporcionado.");

        GoogleJsonWebSignature.Payload payload;
        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings();
            var clientId = _configuration["Google:ClientId"];
            if (!string.IsNullOrWhiteSpace(clientId) && clientId != "TU_GOOGLE_CLIENT_ID_AQUI")
            {
                settings.Audience = new[] { clientId };
            }
            payload = await GoogleJsonWebSignature.ValidateAsync(dto.IdToken, settings);
        }
        catch (InvalidJwtException)
        {
            return Result<TokenResponseDto>.Fail("Token de Google inválido o expirado.");
        }
        catch (Exception ex)
        {
            return Result<TokenResponseDto>.Fail($"Error al validar con Google: {ex.Message}");
        }

        if (string.IsNullOrWhiteSpace(payload.Email) || !payload.Email.Trim().EndsWith("@virtual.upt.pe", StringComparison.OrdinalIgnoreCase))
        {
            return Result<TokenResponseDto>.Fail("Acceso restringido: Solo se permiten correos institucionales con dominio @virtual.upt.pe.");
        }

        if (!payload.EmailVerified)
        {
            return Result<TokenResponseDto>.Fail("El correo institucional de Google no se encuentra verificado.");
        }

        var googleId = payload.Subject;
        var normalizedEmail = payload.Email.Trim().ToLowerInvariant();

        var user = await _context.Set<Models.User>()
            .Include(u => u.Drivers)
            .FirstOrDefaultAsync(u => u.GoogleId == googleId || u.Email.ToLower() == normalizedEmail);

        bool isNewUser = false;

        if (user == null)
        {
            isNewUser = true;
            var university = await _context.Set<Models.University>()
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Name == "Universidad Privada de Tacna");

            user = new Models.User
            {
                FirstName = !string.IsNullOrWhiteSpace(payload.GivenName) ? payload.GivenName.Trim() : (payload.Name ?? "Usuario").Trim(),
                LastName = !string.IsNullOrWhiteSpace(payload.FamilyName) ? payload.FamilyName.Trim() : string.Empty,
                Email = normalizedEmail,
                IsEmailVerified = true,
                GoogleId = googleId,
                AuthProvider = "Google",
                ProfilePictureUrl = payload.Picture,
                UniversityId = university?.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                LastLoginAt = DateTime.UtcNow
            };

            _context.Set<Models.User>().Add(user);
        }
        else
        {
            if (!user.IsActive)
                return Result<TokenResponseDto>.Fail("La cuenta de usuario está deshabilitada.");

            if (string.IsNullOrEmpty(user.GoogleId))
            {
                user.GoogleId = googleId;
            }

            if (string.IsNullOrEmpty(user.ProfilePictureUrl) && !string.IsNullOrEmpty(payload.Picture))
            {
                user.ProfilePictureUrl = payload.Picture;
            }

            user.IsEmailVerified = true;
            user.LastLoginAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        return Result<TokenResponseDto>.Ok(GenerateTokenResponse(user, isNewUser));
    }

    private TokenResponseDto GenerateTokenResponse(Models.User user, bool isNewUser)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!);
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim("FirstName", user.FirstName),
            new Claim("LastName", user.LastName),
            new Claim("Dni", user.Dni ?? string.Empty),
            new Claim("UniversityId", user.UniversityId?.ToString() ?? string.Empty),
            new Claim("AuthProvider", user.AuthProvider),
            new Claim("ProfilePictureUrl", user.ProfilePictureUrl ?? string.Empty),
            new Claim("IsProfileComplete", user.IsProfileComplete.ToString().ToLower())
        };

        claims.Add(new Claim(ClaimTypes.Role, "User"));

        if (user.IsAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, "Admin"));
        }

        if (user.IsBusDriver)
        {
            claims.Add(new Claim(ClaimTypes.Role, "BusDriver"));
        }

        bool isInternalDriver = false;
        bool isExternalDriver = false;

        if (user.IsDriver)
        {
            bool hasAgreement = user.Drivers != null && user.Drivers.Any(d => d.IsActive && d.AgreementId.HasValue);
            if (hasAgreement || !user.UniversityId.HasValue)
            {
                isExternalDriver = true;
                claims.Add(new Claim(ClaimTypes.Role, "ExternalDriver"));
                claims.Add(new Claim("DriverType", "External"));
            }
            else
            {
                isInternalDriver = true;
                claims.Add(new Claim(ClaimTypes.Role, "InternalDriver"));
                claims.Add(new Claim("DriverType", "Internal"));
            }
        }

        claims.Add(new Claim("IsAdmin", user.IsAdmin.ToString().ToLower()));
        claims.Add(new Claim("IsDriver", user.IsDriver.ToString().ToLower()));
        claims.Add(new Claim("IsBusDriver", user.IsBusDriver.ToString().ToLower()));
        claims.Add(new Claim("IsInternalDriver", isInternalDriver.ToString().ToLower()));
        claims.Add(new Claim("IsExternalDriver", isExternalDriver.ToString().ToLower()));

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

        return new TokenResponseDto
        {
            Token = tokenString,
            Expiration = tokenDescriptor.Expires.Value,
            IsProfileComplete = user.IsProfileComplete,
            IsNewUser = isNewUser
        };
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
