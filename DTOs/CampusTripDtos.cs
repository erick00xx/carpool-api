using System.ComponentModel.DataAnnotations;
using CarpoolApi.Models;

namespace CarpoolApi.DTOs;

/// <summary>
/// DTO para que un pasajero solicite transporte en la calle hacia la universidad (ToUniversity).
/// </summary>
public class CreatePassengerRequestDto
{
    [Required]
    public double PickupLatitude { get; set; }

    [Required]
    public double PickupLongitude { get; set; }

    [MaxLength(255)]
    public string? PickupReference { get; set; } // Ej: "Frente a la botica Inkafarma, casaca azul"
}

/// <summary>
/// DTO para que un conductor publique su salida desde la universidad hacia su hogar/zona (FromUniversity).
/// Incluye la ubicación de su auto en el campus para que los compañeros sepan dónde encontrarlo.
/// </summary>
public class CreateDriverOfferDto
{
    // Ubicación del vehículo dentro del campus
    public double? OriginLatitude { get; set; }
    public double? OriginLongitude { get; set; }

    [MaxLength(255)]
    public string? OriginReference { get; set; } // Ej: "Estacionamiento Puerta 2, frente a Ingeniería"

    // Destino fuera del campus
    public double? DestinationLatitude { get; set; }
    public double? DestinationLongitude { get; set; }

    [Required]
    [MaxLength(255)]
    public string DestinationAddress { get; set; } = string.Empty; // Ej: "Pocollay - Cerca a Plaza Vea"

    [MaxLength(255)]
    public string? RouteNotes { get; set; } // Ej: "Voy por Av. Bolognesi y Av. San Martín"

    [Range(1, 8)]
    public int AvailableSeats { get; set; } = 4;

    public Guid? VehicleId { get; set; }
}

/// <summary>
/// DTO de filtro para que un conductor consulte pasajeros esperando en su camino.
/// </summary>
public class NearbyPassengerFilterDto
{
    [Required]
    public double CurrentLatitude { get; set; }

    [Required]
    public double CurrentLongitude { get; set; }

    public int RadiusMeters { get; set; } = 2500;
}

/// <summary>
/// DTO para que un pasajero en la universidad solicite unirse a un auto de regreso (FromUniversity).
/// </summary>
public class JoinTripRequestDto
{
    public double? PickupLatitude { get; set; }
    public double? PickupLongitude { get; set; }

    [Required]
    [MaxLength(255)]
    public string DropoffReference { get; set; } = string.Empty; // Ej: "Bajo en el Óvalo Bolognesi"
}

/// <summary>
/// DTO para que el conductor acepte o rechace una solicitud de unirse.
/// </summary>
public class RespondJoinRequestDto
{
    public bool Accept { get; set; }

    [MaxLength(255)]
    public string? RejectionReason { get; set; }
}

/// <summary>
/// DTO para motivo de cancelación.
/// </summary>
public class CancelTripDto
{
    [MaxLength(255)]
    public string? Reason { get; set; }
}

/// <summary>
/// DTO con datos de un pasajero esperando que un conductor lo recoja en la calle (ToUniversity).
/// </summary>
public class NearbyPassengerDto
{
    public Guid CampusTripPassengerId { get; set; }
    public Guid PassengerUserId { get; set; }
    public string PassengerName { get; set; } = string.Empty;
    public string? PassengerPhoneNumber { get; set; }
    public double PickupLatitude { get; set; }
    public double PickupLongitude { get; set; }
    public string? PickupReference { get; set; }
    public double DistanceMeters { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO con datos de un auto disponible saliendo de la universidad hacia una zona (FromUniversity).
/// </summary>
public class AvailableDriverTripDto
{
    public Guid CampusTripId { get; set; }
    public Guid DriverUserId { get; set; }
    public string DriverName { get; set; } = string.Empty;
    public string? DriverPhoneNumber { get; set; }
    public string VehicleInfo { get; set; } = string.Empty;
    public string VehiclePlate { get; set; } = string.Empty;
    public string VehicleColor { get; set; } = string.Empty;
    public double? OriginLatitude { get; set; }
    public double? OriginLongitude { get; set; }
    public string? OriginReference { get; set; } // Ubicación del auto en el campus
    public string? DestinationAddress { get; set; }
    public string? RouteNotes { get; set; }
    public int TotalSeats { get; set; }
    public int AvailableSeats { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO con la información de un pasajero individual en un viaje colaborativo.
/// </summary>
public class CampusTripPassengerDto
{
    public Guid CampusTripPassengerId { get; set; }
    public Guid? CampusTripId { get; set; }
    public Guid PassengerUserId { get; set; }
    public string PassengerName { get; set; } = string.Empty;
    public string? PassengerPhoneNumber { get; set; }
    public CampusTripPassengerStatus Status { get; set; }
    public double PickupLatitude { get; set; }
    public double PickupLongitude { get; set; }
    public string? PickupReference { get; set; }
    public string? DropoffReference { get; set; }
    public DateTime? JoinedAt { get; set; }
}

/// <summary>
/// DTO con el detalle completo de un viaje colaborativo y todos sus ocupantes.
/// </summary>
public class CampusTripDetailDto
{
    public Guid CampusTripId { get; set; }
    public string Direction { get; set; } = string.Empty;
    public CampusTripStatus Status { get; set; }
    public Guid? DriverUserId { get; set; }
    public string? DriverName { get; set; }
    public string? DriverPhoneNumber { get; set; }
    public string? VehicleInfo { get; set; }
    public string? VehiclePlate { get; set; }
    public string? VehicleColor { get; set; }
    public double? OriginLatitude { get; set; }
    public double? OriginLongitude { get; set; }
    public string? OriginReference { get; set; }
    public string? DestinationAddress { get; set; }
    public string? RouteNotes { get; set; }
    public int TotalSeats { get; set; }
    public int AvailableSeats { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<CampusTripPassengerDto> Passengers { get; set; } = new();
}

/// <summary>
/// DTO que resume el estado activo del usuario autenticado en la plataforma de carpool.
/// </summary>
public class MyActiveCampusTripDto
{
    public bool HasActiveTrip { get; set; }
    public string Role { get; set; } = "None"; // "Driver" | "Passenger" | "None"
    public CampusTripDetailDto? ActiveCampusTrip { get; set; }
    public CampusTripPassengerDto? ActivePassenger { get; set; }
}

/// <summary>
/// DTO enviado por el conductor de CampusTrip para actualizar la ubicación GPS de su auto en vivo.
/// </summary>
public class UpdateCampusTripLocationDto
{
    [Required]
    public double Latitude { get; set; }

    [Required]
    public double Longitude { get; set; }

    public double? Heading { get; set; }
    public double? Speed { get; set; }
}

/// <summary>
/// DTO para consultar la ubicación GPS en vivo de un viaje colaborativo (CampusTrip).
/// </summary>
public class CampusTripLocationDto
{
    public Guid CampusTripId { get; set; }
    public Guid? DriverUserId { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateTime? LastLocationUpdate { get; set; }
    public string Status { get; set; } = string.Empty;
}

// =========================================================================
// HISTORIAL, LISTADO ADMIN Y REPORTES
// =========================================================================

public class CampusTripFilterDto
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public CampusTripStatus? Status { get; set; }
    public Guid? UniversityId { get; set; }
    public string? Direction { get; set; }
    public Guid? DriverUserId { get; set; }
    public Guid? PassengerUserId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? SearchTerm { get; set; }
    public string? SortBy { get; set; } = "CreatedAt";
    public bool SortDescending { get; set; } = true;
}

public class CampusTripListDto
{
    public Guid Id { get; set; }
    public Guid UniversityId { get; set; }
    public string UniversityName { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public CampusTripStatus Status { get; set; }
    public Guid? DriverUserId { get; set; }
    public string? DriverName { get; set; }
    public string? VehiclePlate { get; set; }
    public int TotalSeats { get; set; }
    public int AvailableSeats { get; set; }
    public int PassengerCount { get; set; }
    public string? OriginReference { get; set; }
    public string? DestinationAddress { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class UserCampusTripHistoryFilterDto
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public string? Role { get; set; } // "Driver" | "Passenger"
    public string? Direction { get; set; }
    public CampusTripStatus? Status { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}

public class UserCampusTripHistoryItemDto
{
    public Guid Id { get; set; }
    public string Direction { get; set; } = string.Empty;
    public CampusTripStatus Status { get; set; }
    public string MyRole { get; set; } = string.Empty; // "Driver" | "Passenger"
    public string UniversityName { get; set; } = string.Empty;
    public string? DriverName { get; set; }
    public string? OriginReference { get; set; }
    public string? DestinationAddress { get; set; }
    public int TotalSeats { get; set; }
    public int AvailableSeats { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class CampusTripReportFilterDto
{
    public Guid? UniversityId { get; set; }
    public string? Direction { get; set; }
    public CampusTripStatus? Status { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}

public class CampusTripReportDto
{
    public int TotalTrips { get; set; }
    public int TotalOpen { get; set; }
    public int TotalInProgress { get; set; }
    public int TotalCompleted { get; set; }
    public int TotalCancelled { get; set; }
    public int TotalToUniversity { get; set; }
    public int TotalFromUniversity { get; set; }
    public int TotalSeatsOffered { get; set; }
    public int TotalPassengers { get; set; }
    public double AveragePassengersPerTrip { get; set; }
}
