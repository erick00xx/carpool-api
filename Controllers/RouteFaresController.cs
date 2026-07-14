using System.Security.Claims;
using CarpoolApi.DTOs;
using CarpoolApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class RouteFaresController : ControllerBase
{
    private readonly IRouteFareService _routeFareService;

    public RouteFaresController(IRouteFareService routeFareService)
    {
        _routeFareService = routeFareService;
    }

    [HttpGet]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Administrador / Usuario. Lista todas las tarifas de rutas configuradas en el sistema.")]
    public async Task<IActionResult> GetAllFares()
    {
        var result = await _routeFareService.GetAllFaresAsync();
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpGet("missing")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Administrador. Lista todas las combinaciones posibles de paraderos de origen (IsPickupPoint) y destino (IsDropoffPoint) activos a las que aún no se les ha configurado un precio.")]
    public async Task<IActionResult> GetMissingFares()
    {
        var result = await _routeFareService.GetMissingRouteFaresAsync();
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Administrador. Crea una nueva tarifa para una ruta o actualiza el precio si la ruta ya cuenta con una tarifa registrada.")]
    public async Task<IActionResult> SaveFare([FromBody] SaveRouteFareDto dto)
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }
        var result = await _routeFareService.SaveFareAsync(dto, userId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpDelete("{id}")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Administrador. Elimina una tarifa de ruta configurada según su ID.")]
    public async Task<IActionResult> DeleteFare(Guid id)
    {
        var result = await _routeFareService.DeleteFareAsync(id);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }
}
