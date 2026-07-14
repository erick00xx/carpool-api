using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class RideService : IRideService
{
    private readonly ApplicationDbContext _context;
    public RideService(ApplicationDbContext context)
    {
        _context = context;
    }
    public async Task<Result<RideDto>> GetResultAsync(Guid rideId)
    {
        var ride = await _context.Rides
            .Where(r => r.Id == rideId)
            .Select(r => new RideDto
            {
                Id = r.Id,
                UniversityId = r.UniversityId,
                OriginStopPointId = r.OriginStopPointId,
                OriginStopPointName = r.OriginStopPoint.Name,
                DestinationStopPointId = r.DestinationStopPointId,
                DestinationStopPointName = r.DestinationStopPoint != null ? r.DestinationStopPoint.Name : null,
                DriverId = r.DriverId,
                DriverFirstName = r.Driver != null ? r.Driver.User.FirstName : null,
                DriverLastName = r.Driver != null ? r.Driver.User.LastName : null,
                DriverArrived = r.DriverArrivedAt != null ? true : false,
                VehicleId = r.VehicleId,
                Direction = r.Direction,
                MaxSeats = r.MaxSeats,
                CurrentSeats = r.CurrentSeats,
                Status = r.Status,
                StatusChangedAt = r.StatusChangedAt,
                Passengers = r.RidePassengers.Select(rp => new RidePassengerDto
                {
                    UserId = rp.UserId,
                    FirstName = rp.User.FirstName,
                    LastName = rp.User.LastName,
                    PassengerStatus = rp.Status
                }).ToList(),
                TotalPrice = r.TotalPrice,
                PricePerPassenger = r.CurrentSeats > 0 ? r.TotalPrice / r.CurrentSeats : 0
            })
            .FirstOrDefaultAsync();


        if (ride == null)
            return Result<RideDto>.Fail("Ride no encontrado.");

        return Result<RideDto>.Ok(ride);
    }


}