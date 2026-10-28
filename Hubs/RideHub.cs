using System.Security.Claims;
using CarpoolApi.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CarpoolApi.Hubs;

/// <summary>
/// Hub central de SignalR para el sistema de carpool.
/// 
/// GRUPOS:
///   "ride:{rideId}"  → Todos los miembros de un ride (pasajeros + conductor)
///   "drivers"        → Conductores disponibles buscando rides
///
/// FLUJO ESPERADO DEL CLIENTE:
///   1. Pasajero llama al endpoint REST /api/v1/ridesearch/search
///   2. Con el rideId de la respuesta, llama a InvokeAsync("JoinRideGroup", rideId)
///   3. El conductor llama a InvokeAsync("JoinDriversGroup")
///   4. Al aceptar un ride, el conductor llama a JoinRideGroup con ese rideId
/// </summary>
[Authorize]
public class RideHub : Hub
{
    private const string DriversGroup = "drivers";

    /// <summary>
    /// El pasajero se une al grupo de su ride para recibir eventos en tiempo real.
    /// Debe llamarse después de que el REST endpoint devuelva el rideId.
    /// </summary>
    public async Task JoinRideGroup(Guid rideId)
    {
        var groupName = GetRideGroupName(rideId);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[SignalR] Usuario {userId} se unió al grupo {groupName}.");
    }

    /// <summary>
    /// El conductor se une al grupo global de conductores para recibir notificaciones
    /// de nuevos rides disponibles (rides en estado SearchingDriver).
    /// </summary>
    public async Task JoinDriversGroup()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, DriversGroup);

        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[SignalR] Conductor {userId} se unió al grupo '{DriversGroup}'.");
    }

    /// <summary>
    /// El conductor sale del grupo global cuando acepta un ride y ya no está disponible.
    /// </summary>
    public async Task LeaveDriversGroup()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, DriversGroup);

        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[SignalR] Conductor {userId} salió del grupo '{DriversGroup}'.");
    }

    /// <summary>
    /// El usuario sale del grupo de su ride (por ejemplo, al cancelar).
    /// </summary>
    public async Task LeaveRideGroup(Guid rideId)
    {
        var groupName = GetRideGroupName(rideId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[SignalR] Usuario {userId} salió del grupo {groupName}.");
    }

    /// <summary>
    /// Permite al conductor emitir la ubicación GPS de su vehículo en tiempo real por WebSocket
    /// a todos los pasajeros miembros del grupo del ride.
    /// </summary>
    public async Task SendRideLocation(Guid rideId, double latitude, double longitude, double? heading = null, double? speed = null)
    {
        var groupName = GetRideGroupName(rideId);
        var userIdClaim = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? driverUserId = Guid.TryParse(userIdClaim, out var parsedGuid) ? parsedGuid : null;

        await Clients.Group(groupName).SendAsync("RideLocationUpdated", new RideLocationUpdatedEvent
        {
            RideId = rideId,
            DriverId = driverUserId,
            Latitude = latitude,
            Longitude = longitude,
            Heading = heading,
            Speed = speed,
            UpdatedAt = DateTime.UtcNow
        });
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[SignalR] Conexión cerrada para usuario {userId}. Causa: {exception?.Message ?? "cierre normal"}");
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Nombre de grupo estándar para un ride. Centralizado aquí para consistencia.
    /// </summary>
    public static string GetRideGroupName(Guid rideId) => $"ride:{rideId}";

    /// <summary>
    /// Nombre de grupo estándar para un viaje universitario colaborativo (CampusTrip).
    /// </summary>
    public static string GetCampusTripGroupName(Guid tripId) => $"campustrip:{tripId}";

    public async Task JoinCampusTripGroup(Guid tripId)
    {
        var groupName = GetCampusTripGroupName(tripId);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[SignalR] Usuario {userId} se unió al grupo colaborativo {groupName}.");
    }

    public async Task LeaveCampusTripGroup(Guid tripId)
    {
        var groupName = GetCampusTripGroupName(tripId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[SignalR] Usuario {userId} salió del grupo colaborativo {groupName}.");
    }

    /// <summary>
    /// Nombre de grupo estándar para todos los buses de una universidad.
    /// </summary>
    public static string GetUniversityBusesGroupName(Guid universityId) => $"university-buses:{universityId}";
    public static string GetUniversityBusRouteGroupName(Guid universityId, string routeName) => $"university-buses:{universityId}:{routeName.Trim().ToLowerInvariant()}";

    public async Task JoinUniversityBusesGroup(Guid universityId, string? routeName = null)
    {
        var groupName = GetUniversityBusesGroupName(universityId);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        if (!string.IsNullOrWhiteSpace(routeName))
        {
            var routeGroupName = GetUniversityBusRouteGroupName(universityId, routeName);
            await Groups.AddToGroupAsync(Context.ConnectionId, routeGroupName);
        }

        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[SignalR] Usuario {userId} se unió al canal de buses de la universidad {groupName} (Ruta: {routeName ?? "Todas"}).");
    }

    public async Task LeaveUniversityBusesGroup(Guid universityId, string? routeName = null)
    {
        var groupName = GetUniversityBusesGroupName(universityId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

        if (!string.IsNullOrWhiteSpace(routeName))
        {
            var routeGroupName = GetUniversityBusRouteGroupName(universityId, routeName);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, routeGroupName);
        }

        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[SignalR] Usuario {userId} salió del canal de buses de la universidad {groupName} (Ruta: {routeName ?? "Todas"}).");
    }
}
