using CarpoolApi.Models;

namespace CarpoolApi.DTOs;

public class RideDto
{
    public Guid Id { get; set; }
    public Guid UniversityId { get; set; }
    public Guid OriginStopPointId { get; set; }
    public string OriginStopPointName { get; set; } = string.Empty;
    public Guid? DestinationStopPointId { get; set; }
    public string? DestinationStopPointName { get; set; } = string.Empty;
    public Guid? DriverId { get; set; }
    public string? DriverFirstName { get; set; }
    public string? DriverLastName { get; set; }
    public bool DriverArrived { get; set; }
    public Guid? VehicleId { get; set; }
    public string Direction { get; set; } = string.Empty;
    public int MaxSeats { get; set; }
    public int CurrentSeats { get; set; }
    public RideStatus Status { get; set; }
    public string StatusDescription => Status.ToString();
    public DateTime StatusChangedAt { get; set; }
    public List<RidePassengerDto> Passengers { get; set; } = new List<RidePassengerDto>();
    public decimal TotalPrice { get; set; }
    public decimal PricePerPassenger { get; set; }
}

public class RidePassengerDto
{
    public Guid UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public RidePassengerStatus PassengerStatus { get; set; }
    public string PassengerStatusDescription => PassengerStatus.ToString();
}