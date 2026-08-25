using System.Security.Claims;
using CarpoolApi.DTOs;
using CarpoolApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class RatingsController : ControllerBase
{
    private readonly IRatingService _ratingService;

    public RatingsController(IRatingService ratingService)
    {
        _ratingService = ratingService;
    }

    /// <summary>
    /// Rol: Pasajero. Envía una calificación y reseña para el conductor de un viaje completado.
    /// </summary>
    [HttpPost("driver")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Pasajero. Permite calificar al conductor de un viaje completado (Score: 1 = Bad, 2 = Neutral, 3 = Good)")]
    public async Task<IActionResult> RateDriver([FromBody] CreateDriverRatingDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { error = "Usuario no autenticado." });

        var result = await _ratingService.SubmitDriverRatingAsync(userId, dto);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(new { message = "Calificación enviada correctamente al conductor." });
    }

    /// <summary>
    /// Rol: Conductor. Envía calificaciones y reseñas para los pasajeros de un viaje completado (individual o en lote).
    /// </summary>
    [HttpPost("passengers")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Conductor. Permite calificar a los pasajeros de un viaje completado (individual o lote)")]
    public async Task<IActionResult> RatePassengers([FromBody] CreateBatchPassengerRatingsDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { error = "Usuario no autenticado." });

        var result = await _ratingService.SubmitPassengerRatingsAsync(userId, dto);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(new { message = "Calificaciones enviadas correctamente a los pasajeros." });
    }

    /// <summary>
    /// Obtiene el resumen de reputación y puntuación del usuario autenticado.
    /// </summary>
    [HttpGet("my-summary")]
    [Authorize]
    [SwaggerOperation(Summary = "Obtiene el resumen de reputación, promedio de puntuación y delay asignado del usuario autenticado")]
    public async Task<IActionResult> GetMyRatingSummary()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { error = "Usuario no autenticado." });

        var result = await _ratingService.GetUserRatingSummaryAsync(userId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Obtiene el resumen de reputación y puntuación de cualquier usuario por su ID.
    /// </summary>
    [HttpGet("user/{userId:guid}")]
    [Authorize]
    [SwaggerOperation(Summary = "Obtiene el resumen de reputación y puntuación de un usuario específico")]
    public async Task<IActionResult> GetUserRatingSummary(Guid userId)
    {
        var result = await _ratingService.GetUserRatingSummaryAsync(userId);
        if (!result.IsSuccess)
            return NotFound(result.Error);

        return Ok(result.Value);
    }
}
