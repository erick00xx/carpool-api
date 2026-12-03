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

public class RideReportFilterDto
{
    public Guid? UniversityId { get; set; }
    public string? Direction { get; set; }
    public RideStatus? Status { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}

public class RideReportDto
{
    public int TotalRides { get; set; }
    public int TotalCompleted { get; set; }
    public int TotalCancelled { get; set; }
    public int TotalInProgress { get; set; }
    public int TotalPending { get; set; }
    public int TotalToUniversity { get; set; }
    public int TotalFromUniversity { get; set; }
    public int TotalPassengers { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal AverageFare { get; set; }
    public double AveragePassengersPerRide { get; set; }
}
