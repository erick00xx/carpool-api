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

// =========================================================================
// EVENTOS SIGNALR PARA MOVILIDAD UNIVERSITARIA COLABORATIVA (CAMPUS TRIPS)
// =========================================================================

/// <summary>
/// Emitido cuando un pasajero solicita unirse a un viaje de salida (FromUniversity).
/// </summary>
public class CampusJoinRequestedEvent
{
    public Guid CampusTripId { get; set; }
    public Guid CampusTripPassengerId { get; set; }
    public Guid PassengerUserId { get; set; }
    public string PassengerName { get; set; } = string.Empty;
    public string DropoffReference { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Emitido al pasajero cuando un conductor acepta su solicitud (Ida o Vuelta).
/// </summary>
public class CampusPassengerAcceptedEvent
{
    public Guid CampusTripId { get; set; }
    public Guid CampusTripPassengerId { get; set; }
    public string DriverName { get; set; } = string.Empty;
    public string? DriverPhoneNumber { get; set; }
    public string VehicleInfo { get; set; } = string.Empty;
    public string VehiclePlate { get; set; } = string.Empty;
    public string VehicleColor { get; set; } = string.Empty;
    public double? OriginLatitude { get; set; }
    public double? OriginLongitude { get; set; }
    public string? OriginReference { get; set; }
    public int AvailableSeatsRemaining { get; set; }
    public string Message { get; set; } = "Tu compañero ha aceptado llevarte en su auto.";
}

/// <summary>
/// Emitido al pasajero cuando el conductor no acepta su solicitud de bajada.
/// </summary>
public class CampusPassengerRejectedEvent
{
    public Guid CampusTripId { get; set; }
    public string? Reason { get; set; }
    public string Message { get; set; } = "El conductor no podrá llevarte en esta ocasión (ruta no compatible).";
}

/// <summary>
/// Emitido a todos los ocupantes del viaje cuando el auto inicia el trayecto.
/// </summary>
public class CampusTripStartedEvent
{
    public Guid CampusTripId { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public string Message { get; set; } = "El auto ha iniciado el viaje.";
}

/// <summary>
/// Emitido a todos los ocupantes cuando el viaje llega a su destino.
/// </summary>
public class CampusTripCompletedEvent
{
    public Guid CampusTripId { get; set; }
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
    public string Message { get; set; } = "Han llegado al destino con éxito.";
}

/// <summary>
/// Emitido a los pasajeros cuando el conductor cancela el viaje.
/// </summary>
public class CampusTripCancelledByDriverEvent
{
    public Guid CampusTripId { get; set; }
    public string DriverName { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string Message { get; set; } = "El conductor ha cancelado el viaje.";
    public DateTime CancelledAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Emitido al conductor cuando un pasajero cancela su solicitud o recojo.
/// </summary>
public class CampusPassengerCancelledEvent
{
    public Guid CampusTripId { get; set; }
    public Guid CampusTripPassengerId { get; set; }
    public string PassengerName { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public int AvailableSeatsNow { get; set; }
    public string Message { get; set; } = "Un pasajero ha cancelado su recojo. El asiento ha sido liberado.";
    public DateTime CancelledAt { get; set; } = DateTime.UtcNow;
}

// =========================================================================
// EVENTOS SIGNALR PARA BUSES UNIVERSITARIOS (UPT)
// =========================================================================

/// <summary>
/// Emitido a los estudiantes cuando el bus de la universidad actualiza su ubicación GPS en vivo.
/// </summary>
public class BusLocationUpdatedEvent
{
    public Guid BusId { get; set; }
    public string BusName { get; set; } = string.Empty;
    public string? RouteName { get; set; } // "Ruta A", "Ruta B"
    public string? RouteDestination { get; set; } // "Cono Sur", "Cono Norte / Centro"
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? Heading { get; set; }
    public double? Speed { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Emitido cuando el chofer inicia o detiene la transmisión en vivo del bus.
/// </summary>
public class BusStatusUpdatedEvent
{
    public Guid BusId { get; set; }
    public string BusName { get; set; } = string.Empty;
    public string? RouteName { get; set; } // "Ruta A", "Ruta B"
    public string? RouteDestination { get; set; }
    public bool IsSharingLocation { get; set; }
    public string? DriverName { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

// =========================================================================
// NUEVOS EVENTOS SIGNALR PARA READY, REUBICACIÓN Y UBICACIÓN EN VIVO
// =========================================================================

/// <summary>
/// Emitido al grupo del ride cuando un pasajero cambia su estado de preparado/listo (Ready).
/// </summary>
public class PassengerReadyStatusEvent
{
    public Guid RideId { get; set; }
    public Guid PassengerUserId { get; set; }
    public string PassengerFirstName { get; set; } = string.Empty;
    public RidePassengerStatus Status { get; set; }
    public int ReadyCount { get; set; }
    public int TotalPassengers { get; set; }
    public bool AllPassengersReady { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Emitido al grupo del ride cuando alguien abandona y los pasajeros en Ready se revierten a Joined.
/// </summary>
public class RidePassengersUnreadiedEvent
{
    public Guid RideId { get; set; }
    public string Reason { get; set; } = "Un pasajero abandonó el grupo. El estado de preparación ha sido reiniciado a búsqueda de pasajeros.";
    public List<Guid> UnreadiedPassengerUserIds { get; set; } = [];
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Emitido al grupo de un ride cuando es fusionado/reubicado en otro ride compatible.
/// </summary>
public class RideMergedEvent
{
    public Guid SourceRideId { get; set; }
    public Guid TargetRideId { get; set; }
    public string Message { get; set; } = string.Empty;
    public int NewCurrentSeats { get; set; }
    public int MaxSeats { get; set; }
    public DateTime MergedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Emitido al grupo del ride en tiempo real con la ubicación GPS del vehículo del conductor.
/// </summary>
public class RideLocationUpdatedEvent
{
    public Guid RideId { get; set; }
    public Guid? DriverId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? Heading { get; set; }
    public double? Speed { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Emitido a los ocupantes de un CampusTrip con la ubicación GPS en vivo del vehículo del compañero conductor.
/// </summary>
public class CampusTripLocationUpdatedEvent
{
    public Guid CampusTripId { get; set; }
    public Guid? DriverUserId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? Heading { get; set; }
    public double? Speed { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
