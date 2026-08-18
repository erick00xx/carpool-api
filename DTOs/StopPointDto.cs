using CarpoolApi.Models;

namespace CarpoolApi.DTOs;

public class StopPointCreateDto
{
    public Guid? UniversityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; }
    public string Address { get; set; } = string.Empty;
    public bool IsPickupPoint { get; set; }
    public bool IsDropoffPoint { get; set; }
}

public class StopPointUpdateDto
{
    public Guid? UniversityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; }
    public string Address { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsPickupPoint { get; set; }
    public bool IsDropoffPoint { get; set; }
}

public class StopPointsDto
{
    public Guid Id { get; set; }
    public Guid? UniversityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; }
    public string Address { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsPickupPoint { get; set; }
    public bool IsDropoffPoint { get; set; }
}

/// <summary>
/// DTO optimizado para el listado de paraderos en el panel de administración con métricas clave.
/// </summary>
public class StopPointListDto
{
    public Guid Id { get; set; }
    public Guid? UniversityId { get; set; }
    public string? UniversityName { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; }
    public bool IsActive { get; set; }
    public bool IsPickupPoint { get; set; }
    public bool IsDropoffPoint { get; set; }
    public DateTime CreatedAt { get; set; }

    // Métricas acumuladas del paradero
    public int TotalOriginRidesCount { get; set; }
    public int TotalDestinationRidesCount { get; set; }
    public int TotalRidesCount => TotalOriginRidesCount + TotalDestinationRidesCount;
    public int TotalActiveRidesCount { get; set; }
    public int TotalPassengersServed { get; set; }
}

/// <summary>
/// DTO completo e integral para el detalle del paradero en el panel de administración.
/// </summary>
public class StopPointDetailDto
{
    public Guid Id { get; set; }
    public Guid? UniversityId { get; set; }
    public string? UniversityName { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; }
    public bool IsActive { get; set; }
    public bool IsPickupPoint { get; set; }
    public bool IsDropoffPoint { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Estadísticas completas
    public StopPointUsageStatsDto UsageStats { get; set; } = new StopPointUsageStatsDto();

    // Tarifas configuradas asociadas
    public List<StopPointFareSummaryDto> FaresFromHere { get; set; } = new List<StopPointFareSummaryDto>();
    public List<StopPointFareSummaryDto> FaresToHere { get; set; } = new List<StopPointFareSummaryDto>();

    // Viajes recientes vinculados
    public List<LinkedRideSummaryDto> RecentRides { get; set; } = new List<LinkedRideSummaryDto>();
}

public class StopPointUsageStatsDto
{
    public int TotalOriginRides { get; set; }
    public int TotalDestinationRides { get; set; }
    public int TotalCompletedRides { get; set; }
    public int TotalInProgressRides { get; set; }
    public int TotalCancelledRides { get; set; }
    public int TotalPassengersServed { get; set; }
}

public class StopPointFareSummaryDto
{
    public Guid RouteFareId { get; set; }
    public Guid TargetStopPointId { get; set; }
    public string TargetStopPointName { get; set; } = string.Empty;
    public decimal Price { get; set; }
}

public class LinkedRideSummaryDto
{
    public Guid Id { get; set; }
    public string Direction { get; set; } = string.Empty;
    public string OriginStopPointName { get; set; } = string.Empty;
    public string? DestinationStopPointName { get; set; }
    public string? DriverFullName { get; set; }
    public int CurrentSeats { get; set; }
    public int MaxSeats { get; set; }
    public RideStatus Status { get; set; }
    public string StatusDescription => Status.ToString();
    public decimal TotalPrice { get; set; }
    public DateTime CreatedAt { get; set; }
}