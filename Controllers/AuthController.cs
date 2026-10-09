using CarpoolApi.DTOs;
using CarpoolApi.Services;
using CarpoolApi.Shared;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(Result<TokenResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<TokenResponseDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
    {
        var result = await _authService.LoginAsync(loginDto);
        if (!result.IsSuccess)
            return BadRequest(result);

        return Ok(result.Value);
    }

    [HttpPost("google")]
    [ProducesResponseType(typeof(Result<TokenResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<TokenResponseDto>), StatusCodes.Status400BadRequest)]
    [SwaggerOperation(Summary = "Inicia sesión o registra usuario mediante Google Sign-In con verificación de correo @virtual.upt.pe")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginDto googleLoginDto)
    {
        var result = await _authService.GoogleLoginAsync(googleLoginDto);
        if (!result.IsSuccess)
            return BadRequest(result);

        return Ok(result.Value);
    }

    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [SwaggerOperation(Summary = "Envia un correo con el token para resetear la contraseña, por ahora lo envio en la respuesta de este endpoint")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _authService.RequestPasswordResetAsync(dto.Email, ip);

        // Do not reveal whether the email exists. In Development we may return the token in the body for testing.
        if (!result.IsSuccess)
            return BadRequest(result);

        if (!string.IsNullOrEmpty(result.Value.Token))
            return Ok(new { message = "Token generado, en Produccion se enviará al correo, por ahora solo lo muestro.", token = result.Value.Token, url = result.Value.Url });

        return Ok(new { message = "If the account exists, a reset email has been sent." });
    }

    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [SwaggerOperation(Summary = "Resetea la contraseña usando el token generado en el endpoint de forgot-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        var result = await _authService.ResetPasswordAsync(dto.Token, dto.Password);
        if (!result.IsSuccess)
            return BadRequest(result);

        return Ok(new { message = "Password reset successfully." });
    }
}
