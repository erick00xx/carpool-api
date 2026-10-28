using System.Security.Claims;
using CarpoolApi.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CarpoolApi.Hubs;

/// <summary>
/// Hub dedicado de SignalR para los buses universitarios de la UPT.
/// Ruta: /hubs/bus
/// 
/// GRUPO:
///   "university-buses:{universityId}" -> Todos los estudiantes y conductores suscritos a la flota de buses de su campus.
/// </summary>
[Authorize]
public class UniversityBusHub : Hub
{
    public static string GetUniversityBusesGroupName(Guid universityId) => $"university-buses:{universityId}";
    public static string GetUniversityBusRouteGroupName(Guid universityId, string routeName) => $"university-buses:{universityId}:{routeName.Trim().ToLowerInvariant()}";

    /// <summary>
    /// Los estudiantes o choferes se unen al canal de buses de su universidad para recibir
    /// actualizaciones de estado y ubicación GPS en tiempo real.
    /// Opcionalmente pueden suscribirse a una ruta específica (ej: "Ruta A" o "Ruta B").
    /// </summary>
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
        Console.WriteLine($"[UniversityBusHub] Usuario {userId} conectado al canal {groupName} (Ruta: {routeName ?? "Todas"}).");
    }

    /// <summary>
    /// Sale del canal de buses de la universidad y/o de la ruta específica.
    /// </summary>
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
        Console.WriteLine($"[UniversityBusHub] Usuario {userId} desconectado del canal {groupName} (Ruta: {routeName ?? "Todas"}).");
    }

    /// <summary>
    /// Permite al conductor de bus emitir directamente su ubicación GPS en tiempo real a través del WebSocket
    /// sin sobrecarga HTTP innecesaria, transmitiendo a toda la universidad y al canal de su ruta asignada.
    /// </summary>
    public async Task SendBusLocation(
        Guid busId, 
        string busName, 
        Guid universityId, 
        double latitude, 
        double longitude,
        string? routeName = null,
        string? routeDestination = null,
        double? heading = null,
        double? speed = null)
    {
        var locationEvent = new BusLocationUpdatedEvent
        {
            BusId = busId,
            BusName = busName,
            RouteName = routeName,
            RouteDestination = routeDestination,
            Latitude = latitude,
            Longitude = longitude,
            Heading = heading,
            Speed = speed,
            UpdatedAt = DateTime.UtcNow
        };

        var groupName = GetUniversityBusesGroupName(universityId);
        await Clients.Group(groupName).SendAsync("BusLocationUpdated", locationEvent);

        if (!string.IsNullOrWhiteSpace(routeName))
        {
            var routeGroupName = GetUniversityBusRouteGroupName(universityId, routeName);
            await Clients.Group(routeGroupName).SendAsync("BusLocationUpdated", locationEvent);
        }
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[UniversityBusHub] Conexión abierta para usuario {userId} (ConnectionId: {Context.ConnectionId}).");
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[UniversityBusHub] Conexión cerrada para usuario {userId}. Motivo: {exception?.Message ?? "Normal"}");
        await base.OnDisconnectedAsync(exception);
    }
}
