using CarpoolApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController  ]
[Route("api/v1/[controller]")]
public class RidesController : ControllerBase
{
    private readonly IRideService _rideService;

    public RidesController(IRideService rideService)
    {
        _rideService = rideService;
    }

    [HttpGet("{id}")]
    [Authorize]
    [SwaggerOperation(Summary = "Obtiene el detalle de un ride por id, usar para debugear por ahora xd")]
    public async Task<IActionResult> GetRideById(Guid id)
    {
        var result = await _rideService.GetResultAsync(id);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }
}