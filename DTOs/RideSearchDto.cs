namespace CarpoolApi.DTOs;

// Busca emparejamiento de rides con otros usuarios en el mismo stop point. el flujo es primero emparejar con otros usuarios, y luego buscar conductor.
public class RideSearchDto
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public Guid DestinationStopPointId { get; set; }
    public int MaxSeats { get; set; }
}

// Despues de buscar, puede o no encontrar un ride con pasajeros, si no hay disponibles, crea un ride con 0 pasajeros, si si hay disponible, entonces se une al grupo de usuarios.
public class RideSearchResponse
{
    public Guid RideId { get; set; }
    public bool IsNewRide { get; set; }
    public int PassengerCount { get; set; }
    public int? MaxPassengers { get; set; }
    public string StopPointName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<string> PassengerNames { get; set; } = [];
    public decimal TotalPrice { get; set; }
    public decimal PricePerPassenger { get; set; }
}

public class RidesNearbyResponse
{
    public Guid RideId { get; set; }
    public int PassengerCount { get; set; }
    public Guid OriginStopPointId { get; set; }
    public Guid? DestinationStopPointId { get; set; }
    public string OriginStopPointName { get; set; } = string.Empty;
    public string DestinationStopPointName { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}