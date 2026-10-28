using System.Security.Claims;
using CarpoolApi.DTOs;
using CarpoolApi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class UniversityBusesController : ControllerBase
{
    private readonly IUniversityBusService _busService;

    public UniversityBusesController(IUniversityBusService busService)
    {
        _busService = busService;
    }

    // =========================================================================
    // ENDPOINTS PARA ESTUDIANTES / USUARIOS DE LA UNIVERSIDAD
    // =========================================================================

    [HttpGet]
    [SwaggerOperation(Summary = "Rol: Estudiantes/Todos. Obtiene la lista de buses de la universidad con su estado en vivo, ruta (ej: Ruta A, Ruta B), notas de paradas y horario.")]
    public async Task<IActionResult> GetBuses([FromQuery] string? routeName = null)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "Usuario no autenticado o sin universidad asignada." });

        var result = await _busService.GetBusesByUniversityAsync(auth.Value.universityId, routeName);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    [HttpGet("{busId}")]
    [SwaggerOperation(Summary = "Rol: Estudiantes/Todos. Obtiene el detalle de un bus universitario específico.")]
    public async Task<IActionResult> GetBusById(Guid busId)
    {
        var result = await _busService.GetBusByIdAsync(busId);
        if (!result.IsSuccess) return NotFound(new { error = result.Error });

        return Ok(result.Value);
    }

    [HttpGet("{busId}/location")]
    [SwaggerOperation(Summary = "Rol: Estudiantes/Todos. Endpoint de emergencia para consultar las coordenadas GPS actuales del bus.")]
    public async Task<IActionResult> GetBusLocation(Guid busId)
    {
        var result = await _busService.GetBusByIdAsync(busId);
        if (!result.IsSuccess) return NotFound(new { error = result.Error });

        return Ok(new
        {
            busId = result.Value.Id,
            busName = result.Value.Name,
            routeName = result.Value.RouteName,
            routeDestination = result.Value.RouteDestination,
            isSharingLocation = result.Value.IsSharingLocation,
            latitude = result.Value.CurrentLatitude,
            longitude = result.Value.CurrentLongitude,
            lastLocationUpdate = result.Value.LastLocationUpdate
        });
    }

    // =========================================================================
    // ENDPOINTS PARA CHOFERES DE BUS (SECCIÓN EXCLUSIVA EN LA APP)
    // =========================================================================

    [HttpPut("{busId}/start-sharing")]
    [Authorize(Roles = "BusDriver,Admin")]
    [SwaggerOperation(Summary = "Rol: Chofer de Bus / Admin. El chofer toma el bus y comienza a compartir su ubicación en vivo, opcionalmente asignando o confirmando la ruta.")]
    public async Task<IActionResult> StartSharingLocation(Guid busId, [FromBody] StartSharingBusLocationDto? dto = null)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "Usuario no autenticado." });

        var result = await _busService.StartSharingLocationAsync(busId, auth.Value.userId, dto);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    [HttpPost("{busId}/location")]
    [Authorize(Roles = "BusDriver,Admin")]
    [SwaggerOperation(Summary = "Rol: Chofer de Bus / Admin. Envía ping de coordenadas GPS en vivo para emitirlo a los alumnos por SignalR.")]
    public async Task<IActionResult> UpdateLocation(Guid busId, [FromBody] UpdateBusLocationDto dto)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "Usuario no autenticado." });

        var result = await _busService.UpdateLocationAsync(busId, auth.Value.userId, dto);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(new { success = true });
    }

    [HttpPut("{busId}/stop-sharing")]
    [Authorize(Roles = "BusDriver,Admin")]
    [SwaggerOperation(Summary = "Rol: Chofer de Bus / Admin. El chofer finaliza su jornada o vueltas y detiene la transmisión de ubicación.")]
    public async Task<IActionResult> StopSharingLocation(Guid busId)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "Usuario no autenticado." });

        var result = await _busService.StopSharingLocationAsync(busId, auth.Value.userId);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    // =========================================================================
    // ENDPOINTS ADMINISTRATIVOS (PORTAL WEB / ADMIN)
    // =========================================================================

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [SwaggerOperation(Summary = "Rol: Admin. Registra un nuevo bus universitario para la universidad con notas de ruta y horario.")]
    public async Task<IActionResult> CreateBus([FromBody] CreateUniversityBusDto dto)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "Usuario no autenticado o sin universidad asignada." });

        var result = await _busService.CreateBusAsync(auth.Value.universityId, dto);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    [HttpPut("{busId}")]
    [Authorize(Roles = "Admin")]
    [SwaggerOperation(Summary = "Rol: Admin. Actualiza el nombre, notas de ruta u horario de un bus universitario.")]
    public async Task<IActionResult> UpdateBus(Guid busId, [FromBody] UpdateUniversityBusDto dto)
    {
        var result = await _busService.UpdateBusAsync(busId, dto);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    [HttpDelete("{busId}")]
    [Authorize(Roles = "Admin")]
    [SwaggerOperation(Summary = "Rol: Admin. Desactiva o da de baja un bus universitario.")]
    public async Task<IActionResult> DeleteBus(Guid busId)
    {
        var result = await _busService.DeleteBusAsync(busId);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(new { success = true, message = "Bus desactivado exitosamente." });
    }

    // =========================================================================
    // HELPERS
    // =========================================================================

    private (Guid userId, Guid universityId)? GetAuthData()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var universityIdClaim = User.FindFirstValue("UniversityId");

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return null;

        if (string.IsNullOrEmpty(universityIdClaim) || !Guid.TryParse(universityIdClaim, out var universityId))
            return null;

        return (userId, universityId);
    }
}
