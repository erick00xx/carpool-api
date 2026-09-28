using CarpoolApi.DTOs;
using CarpoolApi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/admin/users")]
[Authorize(Roles = "Admin")]
public class AdminUsersController : ControllerBase
{
    private readonly IUniversityBusService _busService;

    public AdminUsersController(IUniversityBusService busService)
    {
        _busService = busService;
    }

    [HttpPut("{userId}/roles")]
    [SwaggerOperation(Summary = "Panel Admin: Asigna o revoca roles a un usuario (IsAdmin, IsBusDriver, IsDriver).")]
    public async Task<IActionResult> UpdateUserRoles(Guid userId, [FromBody] UpdateUserRolesDto dto)
    {
        var result = await _busService.UpdateUserRolesAsync(userId, dto);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(new { success = true, message = "Roles de usuario actualizados correctamente." });
    }
}
