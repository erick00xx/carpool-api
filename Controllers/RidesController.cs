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
}