using System.Security.Claims;
using CarpoolApi.DTOs;
using CarpoolApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class RidesController : ControllerBase
{
    private readonly IRideService _rideService;

    public RidesController(IRideService rideService)
    {
        _rideService = rideService;
    }

    /// <summary>
    /// Obtiene el listado paginado y filtrado de viajes (Rides) para el panel de administración.
    /// </summary>
    [HttpGet]
    [Authorize]
    [SwaggerOperation(Summary = "Obtiene el listado paginado y filtrado de viajes (Rides) para el panel administrativo")]
    public async Task<IActionResult> GetRides([FromQuery] RideFilterDto filter)
    {
        var result = await _rideService.GetRidesAsync(filter);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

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

    /// <summary>
    /// App Móvil: Obtiene el listado de historial de viajes del usuario autenticado (pasajero o conductor).
    /// </summary>
    [HttpGet("my-history")]
    [Authorize]
    [SwaggerOperation(Summary = "App Móvil: Obtiene el listado paginado y simplificado del historial de viajes del usuario autenticado")]
    public async Task<IActionResult> GetMyRideHistory([FromQuery] UserRideHistoryFilterDto filter)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { error = "Usuario no autenticado." });

        var result = await _rideService.GetUserRideHistoryAsync(userId, filter);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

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

    /// <summary>
    /// App Móvil: Obtiene los detalles de un viaje específico del historial del usuario autenticado.
    /// </summary>
    [HttpGet("my-history/{id:guid}")]
    [Authorize]
    [SwaggerOperation(Summary = "App Móvil: Obtiene los detalles de un viaje específico del historial del usuario autenticado")]
    public async Task<IActionResult> GetMyRideHistoryDetail(Guid id)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { error = "Usuario no autenticado." });

        var result = await _rideService.GetUserRideHistoryDetailAsync(userId, id);
        if (!result.IsSuccess)
            return NotFound(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Obtiene el detalle completo e integral de un viaje (Ride) por su ID para el panel administrativo.
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize]
    [SwaggerOperation(Summary = "Obtiene el detalle completo e integral de un viaje (Ride) por su ID")]
    public async Task<IActionResult> GetRideById(Guid id)
    {
        var result = await _rideService.GetRideDetailAsync(id);
        if (!result.IsSuccess)
            return NotFound(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Obtiene el reporte agregado de viajes (Rides) para el panel administrativo.
    /// </summary>
    [HttpGet("report")]
    [Authorize]
    [SwaggerOperation(Summary = "Obtiene el reporte y estadísticas agregadas de viajes (Rides) para el panel administrativo")]
    public async Task<IActionResult> GetRidesReport([FromQuery] RideReportFilterDto filter)
    {
        var result = await _rideService.GetRidesReportAsync(filter);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }
}