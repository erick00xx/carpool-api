using System.Security.Claims;
using CarpoolApi.DTOs;
using CarpoolApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
public class RideSearchController : ControllerBase
{
    private readonly IRideSearchService _rideSearchService;

    public RideSearchController(IRideSearchService rideSearchService)
    {
        _rideSearchService = rideSearchService;
    }

    [HttpPost("search")]
    [Authorize]
    public async Task<IActionResult> SearchRides([FromBody] RideSearchDto request)
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var univerityIdClaim = User.Claims.FirstOrDefault(c => c.Type == "UniversityId");
        if (univerityIdClaim == null || !Guid.TryParse(univerityIdClaim.Value, out var universityId))
        {
            return BadRequest(new { error = "No se pudo determinar tu universidad" });
        }

        var result = await _rideSearchService.SearchRidesAsync(request, userId, universityId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost("driver/search")]
    [Authorize]
    public async Task<IActionResult> GetRidesNearby([FromBody] RideSearchDto request)
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var result = await _rideSearchService.GetRidesNearbyAsync(request, userId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost("driver/join/{rideId}")]
    [Authorize]
    public async Task<IActionResult> JoinRideAsDriver(Guid rideId)
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var result = await _rideSearchService.JoinRideAsDriverAsync(rideId, userId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost("ENDPOINT_PARA_PRUEBAS/marcar-todos-rides-completados")]
    public async Task<IActionResult> CompleteAllRides()
    {
        var result = await _rideSearchService.CompleteAllRidesAsync();
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }
}