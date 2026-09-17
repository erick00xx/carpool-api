using System.Security.Claims;
using CarpoolApi.DTOs;
using CarpoolApi.Services;
using CarpoolApi.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int pageNumber = 1, 
        [FromQuery] int pageSize = 10,
        [FromQuery] string? fullName = null, 
        [FromQuery] string? email = null)
    {
        var result = await _userService.GetUsersAsync(pageNumber, pageSize, fullName, email);
        
        var response = new
        {
            data = result.Value,
            pagination = new
            {
                pageNumber = result.PageNumber,
                pageSize = result.PageSize,
                totalRecords = result.TotalRecords,
                totalPages = result.TotalPages,
                hasNextPage = result.HasNextPage,
                hasPreviousPage = result.HasPreviousPage
            }
        };
        return Ok(response);
    }

    [HttpGet("{id}")]
    [Authorize]
    public async Task<IActionResult> GetUser(Guid id)
    {
        var result = await _userService.GetUserByIdAsync(id);
        if (!result.IsSuccess)
            return NotFound(result.Error);

        return Ok(result.Value);
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserDto dto)
    {
        var result = await _userService.CreateUserAsync(dto);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPut("{id}")]
    [Authorize]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserDto dto)
    {
        var result = await _userService.UpdateUserAsync(id, dto);
        if (!result.IsSuccess)
        {
            if (result.Error == "User not found")
                return NotFound(result.Error);
            return BadRequest(result.Error);
        }

        return Ok(result.Value);
    }

    [HttpGet("me")]
    [Authorize]
    [SwaggerOperation(Summary = "me dice quien soy yo xd")]
    public async Task<IActionResult> GetCurrentUser()
    {
        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());
        var result = await _userService.GetUserByIdAsync(userId);

        if (!result.IsSuccess)
            return NotFound(result.Error);

        return Ok(result.Value);
    }

    [HttpDelete("{id}")]
    [SwaggerOperation(Summary = "Borra un usuario y todas sus entidades relacionadas (solo para desarrollo)")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        var result = await _userService.DeleteUserAsync(id);
        if (!result.IsSuccess)
        {
            if (result.Error == "User not found")
                return NotFound(result.Error);
            return BadRequest(result.Error);
        }

        return Ok(new { message = "Usuario y todas sus entidades relacionadas han sido eliminados correctamente." });
    }

    /// <summary>
    /// Permite al usuario autenticado solicitar ser conductor, validando su licencia de conducir ante el MTC vía json.pe.
    /// </summary>
    [HttpPost("become-driver")]
    [Authorize]
    [SwaggerOperation(Summary = "Permite a un usuario autenticado postular/activar su perfil de conductor validando su licencia vía json.pe")]
    public async Task<IActionResult> BecomeDriver([FromBody] BecomeDriverDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { error = "Usuario no autenticado." });

        var result = await _userService.BecomeDriverAsync(userId, dto);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }
}
