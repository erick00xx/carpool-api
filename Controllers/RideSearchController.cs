using System.Security.Claims;
using CarpoolApi.DTOs;
using CarpoolApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class RideSearchController : ControllerBase
{
    private readonly IRideSearchService _rideSearchService;

    public RideSearchController(IRideSearchService rideSearchService)
    {
        _rideSearchService = rideSearchService;
    }

    [HttpPost("passenger/search")]
    [Authorize]
    [SwaggerOperation(Summary = "Solo pasajeros: Busca rides disponibles si estás dentro del rango de algun stop point. (Solo rides qye hayan sido creadas 10 minutos antes o menos)")]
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
    [SwaggerOperation(Summary = "Solo choferes: Busca rides en busca de choferes, (+500 metros de tolerancia). Usar este endpoint para pruebas, se debe usar el hub de SignalR para que el chofer se una al grupo de drivers.")]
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
    [SwaggerOperation(Summary = "Solo choferes: Unirse a una ride como chofer de la lista disponible que le salga de rides.")]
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

    [HttpPost("leave")]
    [Authorize]
    [SwaggerOperation(Summary = "Permite a un pasajero o a un chofer abandonar el ride activo en el que se encuentre.")]
    public async Task<IActionResult> LeaveRide()
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var result = await _rideSearchService.LeaveRideAsync(userId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost("driver/arrive")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Conductor. Se ejecuta cuando el conductor llega al paradero de origen. Envía una notificación en tiempo real a los pasajeros.")]
    public async Task<IActionResult> DriverArrive()
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var result = await _rideSearchService.DriverArrivedAsync(userId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost("passenger/confirm-boarding")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Pasajero. Se ejecuta cuando el pasajero confirma su abordaje (está subiendo al vehículo). Si todos confirman y está lleno, inicia el viaje automáticamente.")]
    public async Task<IActionResult> ConfirmBoarding()
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var result = await _rideSearchService.ConfirmPassengerBoardingAsync(userId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost("driver/start-trip")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Conductor. Se ejecuta cuando el conductor desea iniciar el viaje manualmente (ej. si hay menos pasajeros del máximo pero ya confirmaron abordaje y no quieren esperar más).")]
    public async Task<IActionResult> StartTrip()
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var result = await _rideSearchService.StartTripAsync(userId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost("driver/complete-trip")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Conductor. Se ejecuta cuando el conductor ha llegado al destino (universidad). Finaliza el viaje y actualiza los estados en la base de datos.")]
    public async Task<IActionResult> CompleteTrip()
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var result = await _rideSearchService.CompleteTripAsync(userId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost("passenger/close-ride")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Pasajero. Permite a un pasajero cerrar el grupo temprano cuando se cansan de esperar a otros pasajeros, cambiando el estado a Buscar Chofer.")]
    public async Task<IActionResult> CloseRideEarly()
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var result = await _rideSearchService.CloseRideAndSearchDriverAsync(userId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost("driver/confirm-boarding/{passengerUserId}")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Conductor. Permite al conductor confirmar manualmente el abordaje de un pasajero específico (ej. si su celular está apagado o sin datos).")]
    public async Task<IActionResult> ConfirmPassengerBoardingByDriver(Guid passengerUserId)
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var driverUserId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var result = await _rideSearchService.ConfirmPassengerBoardingByDriverAsync(passengerUserId, driverUserId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost("passenger/ready")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Pasajero. Marca al pasajero como preparado/listo. Si todos los pasajeros del grupo están listos, inicia automáticamente la búsqueda de conductor.")]
    public async Task<IActionResult> SetPassengerReady()
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var result = await _rideSearchService.SetPassengerReadyAsync(userId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost("passenger/unready")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Pasajero. Cancela el estado de preparado/listo del pasajero si aún no todos estaban listos.")]
    public async Task<IActionResult> SetPassengerUnready()
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var result = await _rideSearchService.SetPassengerUnreadyAsync(userId);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost("driver/location")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Conductor. Envía la ubicación GPS en vivo del vehículo para seguimiento en mapa y emisión en tiempo real por SignalR.")]
    public async Task<IActionResult> UpdateRideLocation([FromBody] UpdateRideLocationDto dto, [FromQuery] Guid? rideId = null)
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var driverUserId))
        {
            return Unauthorized(new { error = "No estás autenticado xde" });
        }

        var result = await _rideSearchService.UpdateRideLocationAsync(driverUserId, rideId, dto);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpGet("rides/{rideId}/location")]
    [Authorize]
    [SwaggerOperation(Summary = "Rol: Pasajeros/Chofer. Endpoint de emergencia para consultar manualmente la última ubicación GPS conocida del vehículo en el ride.")]
    public async Task<IActionResult> GetRideLocation(Guid rideId)
    {
        var result = await _rideSearchService.GetRideLocationAsync(rideId);
        if (!result.IsSuccess)
            return NotFound(result.Error);

        return Ok(result.Value);
    }

    [HttpPost("ENDPOINT_PARA_PRUEBAS/marcar-todos-rides-completados")]
    [SwaggerOperation(Summary = "Endpoint para pruebas: Marca todos los rides como completados. para poder volver a emparejar. ")]
    public async Task<IActionResult> CompleteAllRides()
    {
        var result = await _rideSearchService.CompleteAllRidesAsync();
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }
}