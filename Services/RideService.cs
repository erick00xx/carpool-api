using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Models;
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

    public async Task<Result<RideDetailDto>> GetRideDetailAsync(Guid rideId)
    {
        var ride = await _context.Rides
            .AsNoTracking()
            .Where(r => r.Id == rideId)
            .Select(r => new RideDetailDto
            {
                Id = r.Id,
                UniversityId = r.UniversityId,
                UniversityName = r.University.Name,
                Direction = r.Direction,
                MaxSeats = r.MaxSeats,
                CurrentSeats = r.CurrentSeats,
                Status = r.Status,
                StatusChangedAt = r.StatusChangedAt,
                DriverArrivedAt = r.DriverArrivedAt,
                CreatedAt = r.CreatedAt,
                TotalPrice = r.TotalPrice,
                PricePerPassenger = r.CurrentSeats > 0 ? r.TotalPrice / r.CurrentSeats : 0,

                OriginStopPoint = new RideStopPointDto
                {
                    Id = r.OriginStopPoint.Id,
                    Name = r.OriginStopPoint.Name,
                    Address = r.OriginStopPoint.Address,
                    Latitude = r.OriginStopPoint.Latitude,
                    Longitude = r.OriginStopPoint.Longitude,
                    RadiusMeters = r.OriginStopPoint.RadiusMeters,
                    IsPickupPoint = r.OriginStopPoint.IsPickupPoint,
                    IsDropoffPoint = r.OriginStopPoint.IsDropoffPoint
                },

                DestinationStopPoint = r.DestinationStopPoint != null ? new RideStopPointDto
                {
                    Id = r.DestinationStopPoint.Id,
                    Name = r.DestinationStopPoint.Name,
                    Address = r.DestinationStopPoint.Address,
                    Latitude = r.DestinationStopPoint.Latitude,
                    Longitude = r.DestinationStopPoint.Longitude,
                    RadiusMeters = r.DestinationStopPoint.RadiusMeters,
                    IsPickupPoint = r.DestinationStopPoint.IsPickupPoint,
                    IsDropoffPoint = r.DestinationStopPoint.IsDropoffPoint
                } : null,

                Driver = r.Driver != null ? new DriverDetailDto
                {
                    Id = r.Driver.Id,
                    UserId = r.Driver.UserId,
                    FirstName = r.Driver.User.FirstName,
                    LastName = r.Driver.User.LastName,
                    Email = r.Driver.User.Email,
                    PhoneNumber = r.Driver.User.PhoneNumber,
                    LicenseNumber = r.Driver.LicenseNumber,
                    IsActive = r.Driver.IsActive
                } : null,

                Vehicle = r.Vehicle != null ? new VehicleDetailDto
                {
                    Id = r.Vehicle.Id,
                    PlateNumber = r.Vehicle.PlateNumber,
                    Brand = r.Vehicle.Brand,
                    Model = r.Vehicle.Model,
                    Color = r.Vehicle.Color,
                    IsActive = r.Vehicle.IsActive
                } : null,

                Passengers = r.RidePassengers.Select(rp => new RidePassengerDetailDto
                {
                    Id = rp.Id,
                    UserId = rp.UserId,
                    FirstName = rp.User.FirstName,
                    LastName = rp.User.LastName,
                    Email = rp.User.Email,
                    PhoneNumber = rp.User.PhoneNumber,
                    PassengerStatus = rp.Status,
                    JoinedAt = rp.JoinedAt
                }).ToList()
            })
            .FirstOrDefaultAsync();

        if (ride == null)
            return Result<RideDetailDto>.Fail("Ride no encontrado.");

        return Result<RideDetailDto>.Ok(ride);
    }

    public async Task<PagedResult<IEnumerable<RideListDto>>> GetRidesAsync(RideFilterDto filter)
    {
        var query = _context.Rides.AsNoTracking();

        // Filtros
        if (filter.Status.HasValue)
        {
            query = query.Where(r => r.Status == filter.Status.Value);
        }

        if (filter.UniversityId.HasValue)
        {
            query = query.Where(r => r.UniversityId == filter.UniversityId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Direction))
        {
            var directionTrimmed = filter.Direction.Trim().ToLower();
            query = query.Where(r => r.Direction.ToLower() == directionTrimmed);
        }

        if (filter.OriginStopPointId.HasValue)
        {
            query = query.Where(r => r.OriginStopPointId == filter.OriginStopPointId.Value);
        }

        if (filter.DestinationStopPointId.HasValue)
        {
            query = query.Where(r => r.DestinationStopPointId == filter.DestinationStopPointId.Value);
        }

        if (filter.DriverId.HasValue)
        {
            query = query.Where(r => r.DriverId == filter.DriverId.Value);
        }

        if (filter.PassengerUserId.HasValue)
        {
            query = query.Where(r => r.RidePassengers.Any(rp => rp.UserId == filter.PassengerUserId.Value));
        }

        if (filter.HasDriver.HasValue)
        {
            if (filter.HasDriver.Value)
                query = query.Where(r => r.DriverId != null);
            else
                query = query.Where(r => r.DriverId == null);
        }

        if (filter.StartDate.HasValue)
        {
            query = query.Where(r => r.CreatedAt >= filter.StartDate.Value);
        }

        if (filter.EndDate.HasValue)
        {
            query = query.Where(r => r.CreatedAt <= filter.EndDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(r =>
                (r.Driver != null && (r.Driver.User.FirstName.ToLower().Contains(term) || r.Driver.User.LastName.ToLower().Contains(term))) ||
                (r.Vehicle != null && r.Vehicle.PlateNumber.ToLower().Contains(term)) ||
                (r.OriginStopPoint != null && r.OriginStopPoint.Name.ToLower().Contains(term)) ||
                (r.DestinationStopPoint != null && r.DestinationStopPoint.Name.ToLower().Contains(term))
            );
        }

        // Ordenamiento
        query = (filter.SortBy?.ToLower()) switch
        {
            "status" => filter.SortDescending ? query.OrderByDescending(r => r.Status) : query.OrderBy(r => r.Status),
            "totalprice" => filter.SortDescending ? query.OrderByDescending(r => r.TotalPrice) : query.OrderBy(r => r.TotalPrice),
            _ => filter.SortDescending ? query.OrderByDescending(r => r.CreatedAt) : query.OrderBy(r => r.CreatedAt)
        };

        var totalRecords = await query.CountAsync();
        var pageNumber = filter.PageNumber < 1 ? 1 : filter.PageNumber;
        var pageSize = filter.PageSize < 1 ? 10 : filter.PageSize;

        var rides = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RideListDto
            {
                Id = r.Id,
                UniversityId = r.UniversityId,
                UniversityName = r.University.Name,
                Direction = r.Direction,
                OriginStopPointId = r.OriginStopPointId,
                OriginStopPointName = r.OriginStopPoint.Name,
                DestinationStopPointId = r.DestinationStopPointId,
                DestinationStopPointName = r.DestinationStopPoint != null ? r.DestinationStopPoint.Name : null,
                DriverId = r.DriverId,
                DriverFirstName = r.Driver != null ? r.Driver.User.FirstName : null,
                DriverLastName = r.Driver != null ? r.Driver.User.LastName : null,
                DriverLicenseNumber = r.Driver != null ? r.Driver.LicenseNumber : null,
                DriverArrived = r.DriverArrivedAt != null,
                VehicleId = r.VehicleId,
                VehiclePlateNumber = r.Vehicle != null ? r.Vehicle.PlateNumber : null,
                VehicleBrand = r.Vehicle != null ? r.Vehicle.Brand : null,
                VehicleModel = r.Vehicle != null ? r.Vehicle.Model : null,
                VehicleColor = r.Vehicle != null ? r.Vehicle.Color : null,
                MaxSeats = r.MaxSeats,
                CurrentSeats = r.CurrentSeats,
                TotalActivePassengers = r.RidePassengers.Count(rp => rp.Status != RidePassengerStatus.Cancelled),
                Status = r.Status,
                StatusChangedAt = r.StatusChangedAt,
                CreatedAt = r.CreatedAt,
                TotalPrice = r.TotalPrice,
                PricePerPassenger = r.CurrentSeats > 0 ? r.TotalPrice / r.CurrentSeats : 0
            })
            .ToListAsync();

        return PagedResult<IEnumerable<RideListDto>>.Ok(rides, pageNumber, pageSize, totalRecords);
    }

    public async Task<PagedResult<IEnumerable<UserRideHistoryItemDto>>> GetUserRideHistoryAsync(Guid userId, UserRideHistoryFilterDto filter)
    {
        var query = _context.Rides.AsNoTracking()
            .Where(r => (r.Driver != null && r.Driver.UserId == userId) || r.RidePassengers.Any(rp => rp.UserId == userId));

        if (!string.IsNullOrWhiteSpace(filter.Role))
        {
            var roleTrimmed = filter.Role.Trim().ToLower();
            if (roleTrimmed == "driver")
            {
                query = query.Where(r => r.Driver != null && r.Driver.UserId == userId);
            }
            else if (roleTrimmed == "passenger")
            {
                query = query.Where(r => r.RidePassengers.Any(rp => rp.UserId == userId));
            }
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(r => r.Status == filter.Status.Value);
        }

        query = query.OrderByDescending(r => r.CreatedAt);

        var totalRecords = await query.CountAsync();
        var pageNumber = filter.PageNumber < 1 ? 1 : filter.PageNumber;
        var pageSize = filter.PageSize < 1 ? 10 : filter.PageSize;

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new UserRideHistoryItemDto
            {
                Id = r.Id,
                UniversityId = r.UniversityId,
                UniversityName = r.University.Name,
                Direction = r.Direction,
                OriginStopPointId = r.OriginStopPointId,
                OriginStopPointName = r.OriginStopPoint.Name,
                DestinationStopPointId = r.DestinationStopPointId,
                DestinationStopPointName = r.DestinationStopPoint != null ? r.DestinationStopPoint.Name : null,
                UserRole = (r.Driver != null && r.Driver.UserId == userId) ? "Driver" : "Passenger",
                PassengerStatus = r.RidePassengers.Where(rp => rp.UserId == userId).Select(rp => (RidePassengerStatus?)rp.Status).FirstOrDefault(),
                DriverId = r.DriverId,
                DriverFullName = r.Driver != null ? $"{r.Driver.User.FirstName} {r.Driver.User.LastName}".Trim() : null,
                VehicleInfo = r.Vehicle != null ? $"{r.Vehicle.Brand} {r.Vehicle.Model} ({r.Vehicle.PlateNumber})" : null,
                MaxSeats = r.MaxSeats,
                CurrentSeats = r.CurrentSeats,
                Status = r.Status,
                TotalPrice = r.TotalPrice,
                PricePerPassenger = r.CurrentSeats > 0 ? r.TotalPrice / r.CurrentSeats : 0,
                StatusChangedAt = r.StatusChangedAt,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        return PagedResult<IEnumerable<UserRideHistoryItemDto>>.Ok(items, pageNumber, pageSize, totalRecords);
    }

    public async Task<Result<UserRideHistoryDetailDto>> GetUserRideHistoryDetailAsync(Guid userId, Guid rideId)
    {
        var ride = await _context.Rides
            .AsNoTracking()
            .Where(r => r.Id == rideId && ((r.Driver != null && r.Driver.UserId == userId) || r.RidePassengers.Any(rp => rp.UserId == userId)))
            .Select(r => new UserRideHistoryDetailDto
            {
                Id = r.Id,
                UniversityId = r.UniversityId,
                UniversityName = r.University.Name,
                Direction = r.Direction,
                UserRole = (r.Driver != null && r.Driver.UserId == userId) ? "Driver" : "Passenger",
                PassengerStatus = r.RidePassengers.Where(rp => rp.UserId == userId).Select(rp => (RidePassengerStatus?)rp.Status).FirstOrDefault(),
                MaxSeats = r.MaxSeats,
                CurrentSeats = r.CurrentSeats,
                Status = r.Status,
                StatusChangedAt = r.StatusChangedAt,
                DriverArrivedAt = r.DriverArrivedAt,
                CreatedAt = r.CreatedAt,
                TotalPrice = r.TotalPrice,
                PricePerPassenger = r.CurrentSeats > 0 ? r.TotalPrice / r.CurrentSeats : 0,

                OriginStopPoint = new RideStopPointDto
                {
                    Id = r.OriginStopPoint.Id,
                    Name = r.OriginStopPoint.Name,
                    Address = r.OriginStopPoint.Address,
                    Latitude = r.OriginStopPoint.Latitude,
                    Longitude = r.OriginStopPoint.Longitude,
                    RadiusMeters = r.OriginStopPoint.RadiusMeters,
                    IsPickupPoint = r.OriginStopPoint.IsPickupPoint,
                    IsDropoffPoint = r.OriginStopPoint.IsDropoffPoint
                },

                DestinationStopPoint = r.DestinationStopPoint != null ? new RideStopPointDto
                {
                    Id = r.DestinationStopPoint.Id,
                    Name = r.DestinationStopPoint.Name,
                    Address = r.DestinationStopPoint.Address,
                    Latitude = r.DestinationStopPoint.Latitude,
                    Longitude = r.DestinationStopPoint.Longitude,
                    RadiusMeters = r.DestinationStopPoint.RadiusMeters,
                    IsPickupPoint = r.DestinationStopPoint.IsPickupPoint,
                    IsDropoffPoint = r.DestinationStopPoint.IsDropoffPoint
                } : null,

                Driver = r.Driver != null ? new DriverDetailDto
                {
                    Id = r.Driver.Id,
                    UserId = r.Driver.UserId,
                    FirstName = r.Driver.User.FirstName,
                    LastName = r.Driver.User.LastName,
                    Email = r.Driver.User.Email,
                    PhoneNumber = r.Driver.User.PhoneNumber,
                    LicenseNumber = r.Driver.LicenseNumber,
                    IsActive = r.Driver.IsActive
                } : null,

                Vehicle = r.Vehicle != null ? new VehicleDetailDto
                {
                    Id = r.Vehicle.Id,
                    PlateNumber = r.Vehicle.PlateNumber,
                    Brand = r.Vehicle.Brand,
                    Model = r.Vehicle.Model,
                    Color = r.Vehicle.Color,
                    IsActive = r.Vehicle.IsActive
                } : null,

                Passengers = r.RidePassengers.Select(rp => new RidePassengerDetailDto
                {
                    Id = rp.Id,
                    UserId = rp.UserId,
                    FirstName = rp.User.FirstName,
                    LastName = rp.User.LastName,
                    Email = rp.User.Email,
                    PhoneNumber = rp.User.PhoneNumber,
                    PassengerStatus = rp.Status,
                    JoinedAt = rp.JoinedAt
                }).ToList()
            })
            .FirstOrDefaultAsync();

        if (ride == null)
            return Result<UserRideHistoryDetailDto>.Fail("Viaje no encontrado o no pertenece a tu historial.");

        return Result<UserRideHistoryDetailDto>.Ok(ride);
    }

    public async Task<Result<RideReportDto>> GetRidesReportAsync(RideReportFilterDto filter)
    {
        var query = _context.Rides.AsNoTracking().AsQueryable();

        if (filter.UniversityId.HasValue)
            query = query.Where(r => r.UniversityId == filter.UniversityId.Value);

        if (!string.IsNullOrWhiteSpace(filter.Direction))
            query = query.Where(r => r.Direction == filter.Direction);

        if (filter.Status.HasValue)
            query = query.Where(r => r.Status == filter.Status.Value);

        if (filter.StartDate.HasValue)
            query = query.Where(r => r.CreatedAt >= filter.StartDate.Value);

        if (filter.EndDate.HasValue)
            query = query.Where(r => r.CreatedAt <= filter.EndDate.Value);

        var stats = await query
            .GroupBy(_ => 1)
            .Select(g => new RideReportDto
            {
                TotalRides = g.Count(),
                TotalCompleted = g.Count(r => r.Status == RideStatus.Completed),
                TotalCancelled = g.Count(r => r.Status == RideStatus.Cancelled),
                TotalInProgress = g.Count(r => r.Status == RideStatus.InProgress),
                TotalPending = g.Count(r => r.Status == RideStatus.WaitingForPassengers || r.Status == RideStatus.SearchingDriver || r.Status == RideStatus.DriverAssigned),
                TotalToUniversity = g.Count(r => r.Direction == "ToUniversity"),
                TotalFromUniversity = g.Count(r => r.Direction == "FromUniversity"),
                TotalPassengers = g.Sum(r => r.CurrentSeats),
                TotalRevenue = g.Where(r => r.Status == RideStatus.Completed).Sum(r => r.TotalPrice),
                AverageFare = g.Any() ? g.Average(r => r.TotalPrice) : 0m,
                AveragePassengersPerRide = g.Any() ? g.Average(r => (double)r.CurrentSeats) : 0d
            })
            .FirstOrDefaultAsync();

        return Result<RideReportDto>.Ok(stats ?? new RideReportDto());
    }
}