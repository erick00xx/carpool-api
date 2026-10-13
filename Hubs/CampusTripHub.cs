using System.Security.Claims;
using CarpoolApi.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CarpoolApi.Hubs;

/// <summary>
/// Hub dedicado de SignalR para viajes colaborativos universitarios (CampusTrips).
/// Ruta: /hubs/campustrip
/// 
/// GRUPO:
///   "campustrip:{tripId}" -> Pasajeros y conductor asignados a un viaje universitario específico.
/// </summary>
[Authorize]
public class CampusTripHub : Hub
{
    public static string GetCampusTripGroupName(Guid tripId) => $"campustrip:{tripId}";

    /// <summary>
    /// Pasajeros y conductor se unen a la sala de su viaje para recibir eventos de aceptación, cancelaciones
    /// y coordenadas del vehículo en tiempo real.
    /// </summary>
    public async Task JoinCampusTripGroup(Guid tripId)
    {
        var groupName = GetCampusTripGroupName(tripId);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[CampusTripHub] Usuario {userId} unido al viaje colaborativo {groupName}.");
    }

    /// <summary>
    /// Sale de la sala del viaje colaborativo.
    /// </summary>
    public async Task LeaveCampusTripGroup(Guid tripId)
    {
        var groupName = GetCampusTripGroupName(tripId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[CampusTripHub] Usuario {userId} salió del viaje colaborativo {groupName}.");
    }

    /// <summary>
    /// Permite al conductor emitir su ubicación GPS en vivo directamente por WebSocket
    /// a todos los compañeros en el viaje.
    /// </summary>
    public async Task SendCampusTripLocation(Guid tripId, double latitude, double longitude, double? heading = null, double? speed = null)
    {
        var groupName = GetCampusTripGroupName(tripId);
        var userIdClaim = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? driverUserId = Guid.TryParse(userIdClaim, out var parsedGuid) ? parsedGuid : null;

        await Clients.Group(groupName).SendAsync("CampusTripLocationUpdated", new CampusTripLocationUpdatedEvent
        {
            CampusTripId = tripId,
            DriverUserId = driverUserId,
            Latitude = latitude,
            Longitude = longitude,
            Heading = heading,
            Speed = speed,
            UpdatedAt = DateTime.UtcNow
        });
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[CampusTripHub] Conexión abierta para usuario {userId} (ConnectionId: {Context.ConnectionId}).");
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[CampusTripHub] Conexión cerrada para usuario {userId}. Motivo: {exception?.Message ?? "Normal"}");
        await base.OnDisconnectedAsync(exception);
    }
}
