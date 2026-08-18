using CarpoolApi.Models;

namespace CarpoolApi.DTOs;

public class RideFilterDto
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public RideStatus? Status { get; set; }
    public Guid? UniversityId { get; set; }
    public string? Direction { get; set; }

    public Guid? OriginStopPointId { get; set; }
    public Guid? DestinationStopPointId { get; set; }

    public Guid? DriverId { get; set; }
    public Guid? PassengerUserId { get; set; }
    public bool? HasDriver { get; set; }

    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    public string? SearchTerm { get; set; }

    public string? SortBy { get; set; } = "CreatedAt";
    public bool SortDescending { get; set; } = true;
}
