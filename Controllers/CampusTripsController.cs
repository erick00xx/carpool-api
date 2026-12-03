using System.Security.Claims;
using CarpoolApi.DTOs;
using CarpoolApi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class CampusTripsController : ControllerBase
{
    private readonly ICampusTripService _campusTripService;

    public CampusTripsController(ICampusTripService campusTripService)
    {
        _campusTripService = campusTripService;
    }

    // =========================================================================
    // FLUJO IDA: CALLE -> U (ToUniversity)
    // =========================================================================

    [HttpPost("to-university/request")]
    [SwaggerOperation(Summary = "Rol: Pasajero. Publica solicitud de recojo en la calle hacia la universidad con ubicación y referencia.")]
    public async Task<IActionResult> CreatePassengerRequest([FromBody] CreatePassengerRequestDto dto)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado o no se encontró tu universidad." });

        var result = await _campusTripService.CreatePassengerRequestAsync(auth.Value.userId, auth.Value.universityId, dto);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    [HttpGet("to-university/nearby-passengers")]
    [SwaggerOperation(Summary = "Rol: Conductor. Consulta compañeros esperando en la calle hacia la universidad dentro del radio especificado.")]
    public async Task<IActionResult> GetNearbyPassengers([FromQuery] NearbyPassengerFilterDto filter)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado o no se encontró tu universidad." });

        var result = await _campusTripService.GetNearbyWaitingPassengersAsync(auth.Value.universityId, filter);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    [HttpPost("to-university/accept-passenger/{campusTripPassengerId}")]
    [SwaggerOperation(Summary = "Rol: Conductor. Acepta recoger a un compañero en su camino hacia la universidad usando el campusTripPassengerId (puede aceptar varios).")]
    public async Task<IActionResult> AcceptPassenger(Guid campusTripPassengerId)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado o no se encontró tu universidad." });

        var result = await _campusTripService.AcceptPassengerAsync(campusTripPassengerId, auth.Value.userId, auth.Value.universityId);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    // =========================================================================
    // FLUJO VUELTA: U -> ZONA/CASA (FromUniversity)
    // =========================================================================

    [HttpPost("from-university/offer")]
    [SwaggerOperation(Summary = "Rol: Conductor. Publica oferta de salida desde el campus hacia su hogar/zona, indicando ubicación de su auto en el campus y asientos libres.")]
    public async Task<IActionResult> CreateDriverOffer([FromBody] CreateDriverOfferDto dto)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado o no se encontró tu universidad." });

        var result = await _campusTripService.CreateDriverOfferAsync(auth.Value.userId, auth.Value.universityId, dto);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    [HttpGet("from-university/available-trips")]
    [SwaggerOperation(Summary = "Rol: Pasajero. Consulta autos disponibles saliendo desde el campus con ubicación del auto en campus, destinos y cupos libres.")]
    public async Task<IActionResult> GetAvailableDriverOffers()
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado o no se encontró tu universidad." });

        var result = await _campusTripService.GetAvailableDriverOffersAsync(auth.Value.universityId);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    [HttpPost("from-university/{campusTripId}/join-request")]
    [SwaggerOperation(Summary = "Rol: Pasajero. Solicita unirse al auto de regreso usando el campusTripId e indicando su referencia o zona de bajada.")]
    public async Task<IActionResult> RequestJoinTrip(Guid campusTripId, [FromBody] JoinTripRequestDto dto)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado o no se encontró tu universidad." });

        var result = await _campusTripService.RequestJoinTripAsync(campusTripId, auth.Value.userId, auth.Value.universityId, dto);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    [HttpPut("from-university/{campusTripId}/join-requests/{campusTripPassengerId}/respond")]
    [SwaggerOperation(Summary = "Rol: Conductor. Acepta o rechaza la solicitud de un compañero indicando motivo si es rechazo.")]
    public async Task<IActionResult> RespondJoinRequest(Guid campusTripId, Guid campusTripPassengerId, [FromBody] RespondJoinRequestDto dto)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado o no se encontró tu universidad." });

        var result = await _campusTripService.RespondJoinRequestAsync(campusTripId, campusTripPassengerId, auth.Value.userId, dto);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(new { success = true });
    }

    // =========================================================================
    // CICLO DE VIDA DEL VIAJE
    // =========================================================================

    [HttpPost("{campusTripId}/start")]
    [SwaggerOperation(Summary = "Rol: Conductor. Inicia el recorrido del auto hacia el destino con el campusTripId.")]
    public async Task<IActionResult> StartTrip(Guid campusTripId)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado." });

        var result = await _campusTripService.StartTripAsync(campusTripId, auth.Value.userId);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(new { success = true });
    }

    [HttpPost("{campusTripId}/complete")]
    [SwaggerOperation(Summary = "Rol: Conductor. Finaliza el viaje al haber alcanzado el destino con todos los pasajeros usando el campusTripId.")]
    public async Task<IActionResult> CompleteTrip(Guid campusTripId)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado." });

        var result = await _campusTripService.CompleteTripAsync(campusTripId, auth.Value.userId);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(new { success = true });
    }

    // =========================================================================
    // CANCELACIONES BILATERALES
    // =========================================================================

    [HttpPost("passenger/cancel")]
    [SwaggerOperation(Summary = "Rol: Pasajero. Cancela su solicitud activa o recojo (restaura el asiento del auto si ya fue aceptado).")]
    public async Task<IActionResult> PassengerCancel([FromBody] CancelTripDto? dto)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado." });

        var result = await _campusTripService.PassengerCancelAsync(auth.Value.userId, dto ?? new CancelTripDto());
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(new { success = true });
    }

    [HttpPost("{campusTripId}/driver/cancel")]
    [SwaggerOperation(Summary = "Rol: Conductor. Cancela el viaje completo usando el campusTripId (alerta y libera a todos los pasajeros vinculados).")]
    public async Task<IActionResult> DriverCancelTrip(Guid campusTripId, [FromBody] CancelTripDto? dto)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado." });

        var result = await _campusTripService.DriverCancelTripAsync(campusTripId, auth.Value.userId, dto ?? new CancelTripDto());
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(new { success = true });
    }

    [HttpPost("{campusTripId}/driver/remove-passenger/{campusTripPassengerId}")]
    [SwaggerOperation(Summary = "Rol: Conductor. Retira a un pasajero específico usando campusTripPassengerId (ej: no se presentó en el punto) y recupera el asiento.")]
    public async Task<IActionResult> DriverRemovePassenger(Guid campusTripId, Guid campusTripPassengerId, [FromBody] CancelTripDto? dto)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado." });

        var result = await _campusTripService.DriverRemovePassengerAsync(campusTripId, campusTripPassengerId, auth.Value.userId, dto ?? new CancelTripDto());
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(new { success = true });
    }

    // =========================================================================
    // ESTADO ACTIVO
    // =========================================================================

    [HttpGet("my-active")]
    [SwaggerOperation(Summary = "Obtiene el viaje o solicitud activa del usuario autenticado (sea conductor o pasajero).")]
    public async Task<IActionResult> GetMyActiveTrip()
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado." });

        var result = await _campusTripService.GetMyActiveTripAsync(auth.Value.userId);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    // =========================================================================
    // RASTREO DE UBICACIÓN EN TIEMPO REAL
    // =========================================================================

    [HttpPost("{campusTripId}/location")]
    [SwaggerOperation(Summary = "Rol: Conductor. Envía la ubicación GPS en vivo del vehículo para seguimiento en tiempo real por SignalR.")]
    public async Task<IActionResult> UpdateTripLocation(Guid campusTripId, [FromBody] UpdateCampusTripLocationDto dto)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado." });

        var result = await _campusTripService.UpdateTripLocationAsync(campusTripId, auth.Value.userId, dto);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    [HttpGet("{campusTripId}/location")]
    [SwaggerOperation(Summary = "Rol: Pasajeros/Conductor. Endpoint de emergencia para consultar la última ubicación GPS conocida del vehículo en el viaje colaborativo.")]
    public async Task<IActionResult> GetTripLocation(Guid campusTripId)
    {
        var result = await _campusTripService.GetTripLocationAsync(campusTripId);
        if (!result.IsSuccess) return NotFound(new { error = result.Error });

        return Ok(result.Value);
    }

    // =========================================================================
    // HISTORIAL DE USUARIO, LISTADO ADMIN Y REPORTES
    // =========================================================================

    [HttpGet]
    [SwaggerOperation(Summary = "Panel Admin: Obtiene el listado paginado y filtrado de viajes colaborativos (CampusTrips).")]
    public async Task<IActionResult> GetCampusTrips([FromQuery] CampusTripFilterDto filter)
    {
        var result = await _campusTripService.GetCampusTripsAsync(filter);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.Error });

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

    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Panel Admin: Obtiene el detalle completo de un viaje colaborativo (CampusTrip) por su ID.")]
    public async Task<IActionResult> GetCampusTripById(Guid id)
    {
        var result = await _campusTripService.GetCampusTripDetailAsync(id);
        if (!result.IsSuccess)
            return NotFound(new { error = result.Error });

        return Ok(result.Value);
    }

    [HttpGet("my-history")]
    [SwaggerOperation(Summary = "App Móvil: Obtiene el historial paginado de viajes colaborativos del usuario autenticado (conductor o pasajero).")]
    public async Task<IActionResult> GetMyCampusTripHistory([FromQuery] UserCampusTripHistoryFilterDto filter)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado." });

        var result = await _campusTripService.GetUserCampusTripHistoryAsync(auth.Value.userId, filter);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.Error });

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

    [HttpGet("my-history/{id:guid}")]
    [SwaggerOperation(Summary = "App Móvil: Obtiene el detalle de un viaje colaborativo específico del historial del usuario autenticado.")]
    public async Task<IActionResult> GetMyCampusTripHistoryDetail(Guid id)
    {
        var auth = GetAuthData();
        if (auth == null) return Unauthorized(new { error = "No estás autenticado." });

        var result = await _campusTripService.GetUserCampusTripHistoryDetailAsync(auth.Value.userId, id);
        if (!result.IsSuccess)
            return NotFound(new { error = result.Error });

        return Ok(result.Value);
    }

    [HttpGet("report")]
    [SwaggerOperation(Summary = "Panel Admin: Obtiene el reporte y estadísticas agregadas de viajes colaborativos (CampusTrips).")]
    public async Task<IActionResult> GetCampusTripsReport([FromQuery] CampusTripReportFilterDto filter)
    {
        var result = await _campusTripService.GetCampusTripsReportAsync(filter);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    // =========================================================================
    // PRIVADOS
    // =========================================================================

    private (Guid userId, Guid universityId)? GetAuthData()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var universityIdClaim = User.FindFirstValue("UniversityId");

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return null;

        if (string.IsNullOrEmpty(universityIdClaim) || !Guid.TryParse(universityIdClaim, out var universityId))
            return null;

        return (userId, universityId);
    }
}
