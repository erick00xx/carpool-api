using CarpoolApi.Models;

namespace CarpoolApi.DTOs;

/// <summary>
/// DTO optimizado para el listado/resumen de viajes en el panel de administración.
/// </summary>
public class RideListDto
{
    public Guid Id { get; set; }
    public Guid UniversityId { get; set; }
    public string UniversityName { get; set; } = string.Empty;

    public string Direction { get; set; } = string.Empty; // "ToUniversity" | "FromUniversity"

    // Paraderos resumen
    public Guid OriginStopPointId { get; set; }
    public string OriginStopPointName { get; set; } = string.Empty;
    public Guid? DestinationStopPointId { get; set; }
    public string? DestinationStopPointName { get; set; }

    // Conductor resumen
    public Guid? DriverId { get; set; }
    public string? DriverFirstName { get; set; }
    public string? DriverLastName { get; set; }
    public string? DriverFullName => DriverId.HasValue && (!string.IsNullOrEmpty(DriverFirstName) || !string.IsNullOrEmpty(DriverLastName))
        ? $"{DriverFirstName} {DriverLastName}".Trim()
        : null;
    public string? DriverLicenseNumber { get; set; }
    public bool DriverArrived { get; set; }

    // Vehículo resumen
    public Guid? VehicleId { get; set; }
    public string? VehiclePlateNumber { get; set; }
    public string? VehicleBrand { get; set; }
    public string? VehicleModel { get; set; }
    public string? VehicleColor { get; set; }

    // Capacidad y Pasajeros
    public int MaxSeats { get; set; }
    public int CurrentSeats { get; set; }
    public int TotalActivePassengers { get; set; }

    // Estado
    public RideStatus Status { get; set; }
    public string StatusDescription => Status.ToString();
    public DateTime StatusChangedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    // Precios
    public decimal TotalPrice { get; set; }
    public decimal PricePerPassenger { get; set; }
}

/// <summary>
/// DTO completo e integral para la vista de detalle del viaje en el panel de administración.
/// </summary>
public class RideDetailDto
{
    public Guid Id { get; set; }
    public Guid UniversityId { get; set; }
    public string UniversityName { get; set; } = string.Empty;

    public string Direction { get; set; } = string.Empty;

    public int MaxSeats { get; set; }
    public int CurrentSeats { get; set; }

    public RideStatus Status { get; set; }
    public string StatusDescription => Status.ToString();
    public DateTime StatusChangedAt { get; set; }
    public DateTime? DriverArrivedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public decimal TotalPrice { get; set; }
    public decimal PricePerPassenger { get; set; }

    // Paradero Origen Completo
    public RideStopPointDto OriginStopPoint { get; set; } = null!;

    // Paradero Destino Completo (Opcional)
    public RideStopPointDto? DestinationStopPoint { get; set; }

    // Conductor Completo (Opcional)
    public DriverDetailDto? Driver { get; set; }

    // Vehículo Completo (Opcional)
    public VehicleDetailDto? Vehicle { get; set; }

    // Pasajeros Lista Completa
    public List<RidePassengerDetailDto> Passengers { get; set; } = new List<RidePassengerDetailDto>();
}

public class RideStopPointDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; }
    public bool IsPickupPoint { get; set; }
    public bool IsDropoffPoint { get; set; }
}

public class DriverDetailDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string LicenseNumber { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class VehicleDetailDto
{
    public Guid Id { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class RidePassengerDetailDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public RidePassengerStatus PassengerStatus { get; set; }
    public string PassengerStatusDescription => PassengerStatus.ToString();
    public DateTime JoinedAt { get; set; }
}

/// <summary>
/// Filtros de búsqueda para el historial de viajes del usuario en la app móvil.
/// </summary>
public class UserRideHistoryFilterDto
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    
    /// <summary>
    /// Filtro opcional por rol en el viaje: "Passenger", "Driver" o null/vacío para ambos.
    /// </summary>
    public string? Role { get; set; }
    
    /// <summary>
    /// Filtro opcional por estado del viaje.
    /// </summary>
    public RideStatus? Status { get; set; }
}

/// <summary>
/// DTO simplificado/resumen del historial de viajes para la app móvil.
/// </summary>
public class UserRideHistoryItemDto
{
    public Guid Id { get; set; }
    public Guid UniversityId { get; set; }
    public string UniversityName { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;

    public Guid OriginStopPointId { get; set; }
    public string OriginStopPointName { get; set; } = string.Empty;
    public Guid? DestinationStopPointId { get; set; }
    public string? DestinationStopPointName { get; set; }

    public string UserRole { get; set; } = string.Empty; // "Driver" | "Passenger"
    public RidePassengerStatus? PassengerStatus { get; set; }
    public string? PassengerStatusDescription => PassengerStatus?.ToString();

    public Guid? DriverId { get; set; }
    public string? DriverFullName { get; set; }

    public string? VehicleInfo { get; set; }

    public int MaxSeats { get; set; }
    public int CurrentSeats { get; set; }
    public RideStatus Status { get; set; }
    public string StatusDescription => Status.ToString();

    public decimal TotalPrice { get; set; }
    public decimal PricePerPassenger { get; set; }
    public DateTime StatusChangedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO detallado del historial de un viaje específico para la app móvil.
/// </summary>
public class UserRideHistoryDetailDto
{
    public Guid Id { get; set; }
    public Guid UniversityId { get; set; }
    public string UniversityName { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public string UserRole { get; set; } = string.Empty; // "Driver" | "Passenger"
    public RidePassengerStatus? PassengerStatus { get; set; }
    public string? PassengerStatusDescription => PassengerStatus?.ToString();

    public int MaxSeats { get; set; }
    public int CurrentSeats { get; set; }

    public RideStatus Status { get; set; }
    public string StatusDescription => Status.ToString();
    public DateTime StatusChangedAt { get; set; }
    public DateTime? DriverArrivedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public decimal TotalPrice { get; set; }
    public decimal PricePerPassenger { get; set; }

    public RideStopPointDto OriginStopPoint { get; set; } = null!;
    public RideStopPointDto? DestinationStopPoint { get; set; }

    public DriverDetailDto? Driver { get; set; }
    public VehicleDetailDto? Vehicle { get; set; }

    public List<RidePassengerDetailDto> Passengers { get; set; } = new List<RidePassengerDetailDto>();
}

/// <summary>
/// DTO enviado por el conductor para actualizar la ubicación GPS de su vehículo en el viaje.
/// </summary>
public class UpdateRideLocationDto
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? Heading { get; set; }
    public double? Speed { get; set; }
}

/// <summary>
/// DTO de respuesta para consultar la ubicación GPS en vivo de un viaje.
/// </summary>
public class RideLocationDto
{
    public Guid RideId { get; set; }
    public Guid? DriverId { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateTime? LastLocationUpdate { get; set; }
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// DTO de respuesta al marcarse un pasajero como preparado/listo.
/// </summary>
public class PassengerReadyResponseDto
{
    public Guid RideId { get; set; }
    public Guid PassengerUserId { get; set; }
    public RidePassengerStatus Status { get; set; }
    public int ReadyCount { get; set; }
    public int TotalPassengers { get; set; }
    public bool AllPassengersReady { get; set; }
    public string Message { get; set; } = string.Empty;
}