using System.Security.Claims;
using CarpoolApi.DTOs;
using CarpoolApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RideSearchController : ControllerBase
{
    private readonly IRideSearchService _rideSearchService;

    public RideSearchController(IRideSearchService rideSearchService)
    {
        _rideSearchService = rideSearchService;
    }

    [HttpPost("search")]
    [Authorize]
    public async Task<IActionResult> SearchRides([FromBody] RideSearchRequest request)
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
}