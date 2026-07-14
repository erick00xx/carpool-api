using CarpoolApi.Models;

namespace CarpoolApi.DTOs;

/// <summary>
/// Emitido a todos los miembros del grupo del ride cuando un pasajero se une.
/// </summary>
public class PassengerJoinedEvent
{
    public Guid RideId { get; set; }
    public string PassengerFirstName { get; set; } = string.Empty;
    public int CurrentSeats { get; set; }
    public int MaxSeats { get; set; }
    /// <summary>Nombres de todos los pasajeros actuales del ride.</summary>
    public List<string> AllPassengerNames { get; set; } = [];
    public decimal TotalPrice { get; set; }
    public decimal PricePerPassenger { get; set; }
}

/// <summary>
/// Emitido al grupo del ride cuando alcanza MaxSeats y pasa a SearchingDriver.
/// </summary>
public class RideReadyEvent
{
    public Guid RideId { get; set; }
    public int PassengerCount { get; set; }
    public string StopPointName { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public decimal PricePerPassenger { get; set; }
}

/// <summary>
/// Emitido al grupo global "drivers" cuando un ride nuevo pasa a SearchingDriver.
/// Los conductores disponibles lo recibirán y podrán decidir si aceptarlo.
/// </summary>
public class NewRideAvailableEvent
{
    public Guid RideId { get; set; }
    public string OriginStopPointName { get; set; } = string.Empty;
    public Guid OriginStopPointId { get; set; }
    public int PassengerCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public decimal TotalPrice { get; set; }
}

/// <summary>
/// Emitido al grupo del ride cuando el conductor acepta y se le asigna.
/// </summary>
public class DriverAssignedEvent
{
    public Guid RideId { get; set; }
    public string DriverFirstName { get; set; } = string.Empty;
    public string DriverLastName { get; set; } = string.Empty;
    public string? VehicleBrand { get; set; }
    public string? VehicleModel { get; set; }
    public string? VehiclePlate { get; set; }
    public string? VehicleColor { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal PricePerPassenger { get; set; }
}

/// <summary>
/// Emitido a todos los clientes conectados cuando se usa el endpoint de reset de pruebas.
/// </summary>
public class AllRidesResetEvent
{
    public string Message { get; set; } = "Todos los rides han sido reseteados.";
    public DateTime ResetAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Emitido al grupo del ride cuando un pasajero decide abandonar.
/// </summary>
public class PassengerLeftEvent
{
    public Guid RideId { get; set; }
    public Guid PassengerUserId { get; set; }
    public string PassengerFirstName { get; set; } = string.Empty;
    public int CurrentSeats { get; set; }
    public int MaxSeats { get; set; }
    /// <summary>Nombres de todos los pasajeros restantes.</summary>
    public List<string> AllPassengerNames { get; set; } = [];
    public decimal TotalPrice { get; set; }
    public decimal PricePerPassenger { get; set; }
}

/// <summary>
/// Emitido al grupo del ride cuando el conductor decide abandonar (vuelve a SearchingDriver).
/// </summary>
public class DriverLeftEvent
{
    public Guid RideId { get; set; }
    public string Message { get; set; } = "El conductor ha abandonado el ride.";
    public int CurrentSeats { get; set; }
    public int MaxSeats { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal PricePerPassenger { get; set; }
}

/// <summary>
/// Emitido al grupo del ride cuando este se cancela porque ya no quedan pasajeros.
/// </summary>
public class RideCancelledEvent
{
    public Guid RideId { get; set; }
    public string Reason { get; set; } = "El ride fue cancelado.";
    public DateTime CancelledAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Emitido al grupo "drivers" cuando un ride que estaba en SearchingDriver ya no está disponible
/// (debido a que un pasajero abandonó y el ride volvió a WaitingForPassengers o se canceló).
/// </summary>
public class RideNoLongerAvailableEvent
{
    public Guid RideId { get; set; }
    public string Reason { get; set; } = "El ride ya no está disponible.";
}

/// <summary>
/// Emitido al grupo del ride cuando el conductor llega al paradero.
/// </summary>
public class DriverArrivedEvent
{
    public Guid RideId { get; set; }
    public string Message { get; set; } = "El conductor ha llegado al paradero.";
    public DateTime ArrivedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Emitido al grupo del ride cuando un pasajero confirma su abordaje.
/// </summary>
public class PassengerConfirmedBoardingEvent
{
    public Guid RideId { get; set; }
    public Guid PassengerUserId { get; set; }
    public string PassengerFirstName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    /// <summary>Lista de IDs de usuarios que ya confirmaron abordaje.</summary>
    public List<Guid> ConfirmedPassengerUserIds { get; set; } = [];
}

/// <summary>
/// Emitido al grupo del ride cuando el viaje inicia (InProgress).
/// </summary>
public class RideStartedEvent
{
    public Guid RideId { get; set; }
    public string Message { get; set; } = "El viaje ha iniciado.";
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public decimal TotalPrice { get; set; }
    public decimal PricePerPassenger { get; set; }
}

/// <summary>
/// Emitido al grupo del ride cuando el viaje finaliza (Completed).
/// </summary>
public class RideCompletedEvent
{
    public Guid RideId { get; set; }
    public string Message { get; set; } = "El viaje ha finalizado con éxito.";
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
    public decimal TotalPrice { get; set; }
    public decimal PricePerPassenger { get; set; }
}


