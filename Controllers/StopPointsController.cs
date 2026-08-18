using System.Security.Claims;
using CarpoolApi.DTOs;
using CarpoolApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class StopPointsController : ControllerBase
{
    private readonly IStopPointService _stopPointService;

    public StopPointsController(IStopPointService stopPointService)
    {
        _stopPointService = stopPointService;
    }

    /// <summary>
    /// Obtiene el listado completo (sin paginar) y filtrado de paraderos con métricas acumuladas para el panel de administración.
    /// </summary>
    [HttpGet]
    [Authorize]
    [SwaggerOperation(Summary = "Obtiene el listado completo de paraderos (Stop Points) con métricas acumuladas sin paginación")]
    public async Task<IActionResult> GetStopPoints([FromQuery] StopPointFilterDto filter)
    {
        var result = await _stopPointService.GetStopPointsAsync(filter);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Obtiene el detalle completo de un paradero incluyendo estadísticas, viajes recientes y tarifas configuradas.
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize]
    [SwaggerOperation(Summary = "Obtiene el detalle completo e integral de un paradero (Stop Point) por su ID")]
    public async Task<IActionResult> GetStopPointById(Guid id)
    {
        var result = await _stopPointService.GetStopPointDetailAsync(id);
        if (!result.IsSuccess)
            return NotFound(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Crea un nuevo paradero (Stop Point).
    /// </summary>
    [HttpPost]
    [Authorize]
    [SwaggerOperation(Summary = "Crea un paradero con sus coordenadas y radio de cobertura.")]
    public async Task<IActionResult> CreateStopPoint([FromBody] StopPointCreateDto dto)
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado" });
        }

        var result = await _stopPointService.CreateStopPointAsync(dto);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Actualiza la información de un paradero existente.
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize]
    [SwaggerOperation(Summary = "Actualiza la información de un paradero existente")]
    public async Task<IActionResult> UpdateStopPoint(Guid id, [FromBody] StopPointUpdateDto dto)
    {
        var result = await _stopPointService.UpdateStopPointAsync(id, dto);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Elimina un paradero según su ID.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize]
    [SwaggerOperation(Summary = "Elimina un paradero según su ID")]
    public async Task<IActionResult> DeleteStopPoint(Guid id)
    {
        var result = await _stopPointService.DeleteStopPointAsync(id);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }
}