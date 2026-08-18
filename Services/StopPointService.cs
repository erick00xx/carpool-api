using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Models;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class StopPointService : IStopPointService
{
    private readonly ApplicationDbContext _context;

    public StopPointService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<bool>> CreateStopPointAsync(StopPointCreateDto dto)
    {
        var universityExists = await _context.Universities.AnyAsync(u => u.Id == dto.UniversityId);
        if (dto.UniversityId.HasValue && !universityExists)
            return Result<bool>.Fail("University no encontrada.");

        var alreadyExists = await _context.StopPoints.AnyAsync(sp => sp.Name == dto.Name);
        if (alreadyExists)
            return Result<bool>.Fail("Ya existe un stop point con ese nombre.");

        var stopPoint = new StopPoint
        {
            UniversityId = dto.UniversityId,
            Name = dto.Name,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            RadiusMeters = dto.RadiusMeters,
            Address = dto.Address,
            IsActive = true,
            IsPickupPoint = dto.IsPickupPoint,
            IsDropoffPoint = dto.IsDropoffPoint,
            CreatedAt = DateTime.UtcNow
        };

        _context.StopPoints.Add(stopPoint);
        await _context.SaveChangesAsync();

        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> DeleteStopPointAsync(Guid id)
    {
        var stopPoint = await _context.StopPoints.FindAsync(id);
        if (stopPoint == null)
            return Result<bool>.Fail("Stop point no encontrado.");

        _context.StopPoints.Remove(stopPoint);
        await _context.SaveChangesAsync();
        return Result<bool>.Ok(true);
    }

    public async Task<Result<IEnumerable<StopPointsDto>>> GetAllStopPointsAsync()
    {
        var stopPoints = await _context.StopPoints.ToListAsync();
        var stopPointsDtos = stopPoints.Select(sp => new StopPointsDto
        {
            Id = sp.Id,
            UniversityId = sp.UniversityId,
            Name = sp.Name,
            Latitude = sp.Latitude,
            Longitude = sp.Longitude,
            RadiusMeters = sp.RadiusMeters,
            Address = sp.Address,
            IsActive = sp.IsActive,
            IsPickupPoint = sp.IsPickupPoint,
            IsDropoffPoint = sp.IsDropoffPoint
        });

        return Result<IEnumerable<StopPointsDto>>.Ok(stopPointsDtos);
    }

    public async Task<Result<StopPointsDto?>> GetStopPointByIdAsync(Guid id)
    {
        var stopPoint = await _context.StopPoints.FindAsync(id);
        if (stopPoint == null)
            return Result<StopPointsDto?>.Fail("Stop point no encontrado.");

        var stopPointDto = new StopPointsDto
        {
            Id = stopPoint.Id,
            UniversityId = stopPoint.UniversityId,
            Name = stopPoint.Name,
            Latitude = stopPoint.Latitude,
            Longitude = stopPoint.Longitude,
            RadiusMeters = stopPoint.RadiusMeters,
            Address = stopPoint.Address,
            IsActive = stopPoint.IsActive,
            IsPickupPoint = stopPoint.IsPickupPoint,
            IsDropoffPoint = stopPoint.IsDropoffPoint
        };

        return Result<StopPointsDto?>.Ok(stopPointDto);
    }

    public async Task<Result<bool>> UpdateStopPointAsync(Guid id, StopPointUpdateDto dto)
    {
        var stopPoint = await _context.StopPoints.FindAsync(id);
        if (stopPoint == null)
            return Result<bool>.Fail("Stop point no encontrado.");

        stopPoint.UniversityId = dto.UniversityId;
        stopPoint.Name = dto.Name;
        stopPoint.Latitude = dto.Latitude;
        stopPoint.Longitude = dto.Longitude;
        stopPoint.RadiusMeters = dto.RadiusMeters;
        stopPoint.Address = dto.Address;
        stopPoint.IsActive = dto.IsActive;
        stopPoint.IsPickupPoint = dto.IsPickupPoint;
        stopPoint.IsDropoffPoint = dto.IsDropoffPoint;
        stopPoint.UpdatedAt = DateTime.UtcNow;

        _context.StopPoints.Update(stopPoint);
        await _context.SaveChangesAsync();
        return Result<bool>.Ok(true);
    }

    public async Task<Result<IEnumerable<StopPointListDto>>> GetStopPointsAsync(StopPointFilterDto filter)
    {
        var query = _context.StopPoints.AsNoTracking();

        if (filter.UniversityId.HasValue)
        {
            query = query.Where(sp => sp.UniversityId == filter.UniversityId.Value);
        }

        if (filter.IsActive.HasValue)
        {
            query = query.Where(sp => sp.IsActive == filter.IsActive.Value);
        }

        if (filter.IsPickupPoint.HasValue)
        {
            query = query.Where(sp => sp.IsPickupPoint == filter.IsPickupPoint.Value);
        }

        if (filter.IsDropoffPoint.HasValue)
        {
            query = query.Where(sp => sp.IsDropoffPoint == filter.IsDropoffPoint.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(sp => sp.Name.ToLower().Contains(term) || sp.Address.ToLower().Contains(term));
        }

        var projectedQuery = query.Select(sp => new StopPointListDto
        {
            Id = sp.Id,
            UniversityId = sp.UniversityId,
            UniversityName = sp.University != null ? sp.University.Name : null,
            Name = sp.Name,
            Address = sp.Address,
            Latitude = sp.Latitude,
            Longitude = sp.Longitude,
            RadiusMeters = sp.RadiusMeters,
            IsActive = sp.IsActive,
            IsPickupPoint = sp.IsPickupPoint,
            IsDropoffPoint = sp.IsDropoffPoint,
            CreatedAt = sp.CreatedAt,

            TotalOriginRidesCount = sp.OriginRides.Count(),
            TotalDestinationRidesCount = sp.DestinationRides.Count(),
            TotalActiveRidesCount = sp.OriginRides.Count(r => r.Status == RideStatus.InProgress || r.Status == RideStatus.SearchingDriver || r.Status == RideStatus.DriverAssigned) +
                                    sp.DestinationRides.Count(r => r.Status == RideStatus.InProgress || r.Status == RideStatus.SearchingDriver || r.Status == RideStatus.DriverAssigned),
            TotalPassengersServed = sp.OriginRides.SelectMany(r => r.RidePassengers).Count(rp => rp.Status != RidePassengerStatus.Cancelled) +
                                    sp.DestinationRides.SelectMany(r => r.RidePassengers).Count(rp => rp.Status != RidePassengerStatus.Cancelled)
        });

        projectedQuery = (filter.SortBy?.ToLower()) switch
        {
            "university" => filter.SortDescending ? projectedQuery.OrderByDescending(sp => sp.UniversityName) : projectedQuery.OrderBy(sp => sp.UniversityName),
            "totalrides" => filter.SortDescending ? projectedQuery.OrderByDescending(sp => sp.TotalOriginRidesCount + sp.TotalDestinationRidesCount) : projectedQuery.OrderBy(sp => sp.TotalOriginRidesCount + sp.TotalDestinationRidesCount),
            "createdat" => filter.SortDescending ? projectedQuery.OrderByDescending(sp => sp.CreatedAt) : projectedQuery.OrderBy(sp => sp.CreatedAt),
            _ => filter.SortDescending ? projectedQuery.OrderByDescending(sp => sp.Name) : projectedQuery.OrderBy(sp => sp.Name)
        };

        var items = await projectedQuery.ToListAsync();

        return Result<IEnumerable<StopPointListDto>>.Ok(items);
    }

    public async Task<Result<StopPointDetailDto>> GetStopPointDetailAsync(Guid id)
    {
        var stopPoint = await _context.StopPoints
            .AsNoTracking()
            .Where(sp => sp.Id == id)
            .Select(sp => new
            {
                sp.Id,
                sp.UniversityId,
                UniversityName = sp.University != null ? sp.University.Name : null,
                sp.Name,
                sp.Address,
                sp.Latitude,
                sp.Longitude,
                sp.RadiusMeters,
                sp.IsActive,
                sp.IsPickupPoint,
                sp.IsDropoffPoint,
                sp.CreatedAt,
                sp.UpdatedAt,

                TotalOriginRides = sp.OriginRides.Count(),
                TotalDestinationRides = sp.DestinationRides.Count(),
                TotalCompletedRides = sp.OriginRides.Count(r => r.Status == RideStatus.Completed) + sp.DestinationRides.Count(r => r.Status == RideStatus.Completed),
                TotalInProgressRides = sp.OriginRides.Count(r => r.Status == RideStatus.InProgress) + sp.DestinationRides.Count(r => r.Status == RideStatus.InProgress),
                TotalCancelledRides = sp.OriginRides.Count(r => r.Status == RideStatus.Cancelled) + sp.DestinationRides.Count(r => r.Status == RideStatus.Cancelled),
                TotalPassengersServed = sp.OriginRides.SelectMany(r => r.RidePassengers).Count(rp => rp.Status != RidePassengerStatus.Cancelled) +
                                        sp.DestinationRides.SelectMany(r => r.RidePassengers).Count(rp => rp.Status != RidePassengerStatus.Cancelled)
            })
            .FirstOrDefaultAsync();

        if (stopPoint == null)
            return Result<StopPointDetailDto>.Fail("Stop point no encontrado.");

        var faresFromHere = await _context.RouteFares
            .AsNoTracking()
            .Where(rf => rf.OriginStopPointId == id)
            .Select(rf => new StopPointFareSummaryDto
            {
                RouteFareId = rf.Id,
                TargetStopPointId = rf.DestinationStopPointId,
                TargetStopPointName = rf.DestinationStopPoint.Name,
                Price = rf.Price
            })
            .ToListAsync();

        var faresToHere = await _context.RouteFares
            .AsNoTracking()
            .Where(rf => rf.DestinationStopPointId == id)
            .Select(rf => new StopPointFareSummaryDto
            {
                RouteFareId = rf.Id,
                TargetStopPointId = rf.OriginStopPointId,
                TargetStopPointName = rf.OriginStopPoint.Name,
                Price = rf.Price
            })
            .ToListAsync();

        var recentRides = await _context.Rides
            .AsNoTracking()
            .Where(r => r.OriginStopPointId == id || r.DestinationStopPointId == id)
            .OrderByDescending(r => r.CreatedAt)
            .Take(10)
            .Select(r => new LinkedRideSummaryDto
            {
                Id = r.Id,
                Direction = r.Direction,
                OriginStopPointName = r.OriginStopPoint.Name,
                DestinationStopPointName = r.DestinationStopPoint != null ? r.DestinationStopPoint.Name : null,
                DriverFullName = r.Driver != null ? (r.Driver.User.FirstName + " " + r.Driver.User.LastName).Trim() : null,
                CurrentSeats = r.CurrentSeats,
                MaxSeats = r.MaxSeats,
                Status = r.Status,
                TotalPrice = r.TotalPrice,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        var detailDto = new StopPointDetailDto
        {
            Id = stopPoint.Id,
            UniversityId = stopPoint.UniversityId,
            UniversityName = stopPoint.UniversityName,
            Name = stopPoint.Name,
            Address = stopPoint.Address,
            Latitude = stopPoint.Latitude,
            Longitude = stopPoint.Longitude,
            RadiusMeters = stopPoint.RadiusMeters,
            IsActive = stopPoint.IsActive,
            IsPickupPoint = stopPoint.IsPickupPoint,
            IsDropoffPoint = stopPoint.IsDropoffPoint,
            CreatedAt = stopPoint.CreatedAt,
            UpdatedAt = stopPoint.UpdatedAt,

            UsageStats = new StopPointUsageStatsDto
            {
                TotalOriginRides = stopPoint.TotalOriginRides,
                TotalDestinationRides = stopPoint.TotalDestinationRides,
                TotalCompletedRides = stopPoint.TotalCompletedRides,
                TotalInProgressRides = stopPoint.TotalInProgressRides,
                TotalCancelledRides = stopPoint.TotalCancelledRides,
                TotalPassengersServed = stopPoint.TotalPassengersServed
            },

            FaresFromHere = faresFromHere,
            FaresToHere = faresToHere,
            RecentRides = recentRides
        };

        return Result<StopPointDetailDto>.Ok(detailDto);
    }
}