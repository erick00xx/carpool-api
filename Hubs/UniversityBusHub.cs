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

    /// <summary>
    /// Los estudiantes o choferes se unen al canal de buses de su universidad para recibir
    /// actualizaciones de estado y ubicación GPS en tiempo real.
    /// </summary>
    public async Task JoinUniversityBusesGroup(Guid universityId)
    {
        var groupName = GetUniversityBusesGroupName(universityId);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[UniversityBusHub] Usuario {userId} conectado al canal {groupName}.");
    }

    /// <summary>
    /// Sale del canal de buses de la universidad.
    /// </summary>
    public async Task LeaveUniversityBusesGroup(Guid universityId)
    {
        var groupName = GetUniversityBusesGroupName(universityId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "desconocido";
        Console.WriteLine($"[UniversityBusHub] Usuario {userId} desconectado del canal {groupName}.");
    }

    /// <summary>
    /// Permite al conductor de bus emitir directamente su ubicación GPS en tiempo real a través del WebSocket
    /// sin sobrecarga HTTP innecesaria.
    /// </summary>
    public async Task SendBusLocation(Guid busId, string busName, Guid universityId, double latitude, double longitude)
    {
        var groupName = GetUniversityBusesGroupName(universityId);
        await Clients.Group(groupName).SendAsync("BusLocationUpdated", new BusLocationUpdatedEvent
        {
            BusId = busId,
            BusName = busName,
            Latitude = latitude,
            Longitude = longitude,
            UpdatedAt = DateTime.UtcNow
        });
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
