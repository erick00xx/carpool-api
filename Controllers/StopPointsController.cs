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

    [HttpPost]
    [Authorize]
    [SwaggerOperation(Summary = "Crea una parada, se usa las coordenadas y el raadio para determinar la disponibilidad de busqueda de los usuarios.")]
    public async Task<IActionResult> CreateStopPoint([FromBody] StopPointCreateDto dto)
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var result = await _stopPointService.CreateStopPointAsync(dto);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPut("{id}")]
    [Authorize]
    public async Task<IActionResult> UpdateStopPoint(Guid id, [FromBody] StopPointUpdateDto dto)
    {
        var result = await _stopPointService.UpdateStopPointAsync(id, dto);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> DeleteStopPoint(Guid id)
    {
        var result = await _stopPointService.DeleteStopPointAsync(id);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetAllStopPoints()
    {
        var result = await _stopPointService.GetAllStopPointsAsync();
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpGet("{id}")]
    [Authorize]
    public async Task<IActionResult> GetStopPointById(Guid id)
    {
        var result = await _stopPointService.GetStopPointByIdAsync(id);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }
}