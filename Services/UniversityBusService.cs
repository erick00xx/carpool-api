using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Hubs;
using CarpoolApi.Models;
using CarpoolApi.Services.Interfaces;
using CarpoolApi.Shared;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class UniversityBusService : IUniversityBusService
{
    private readonly ApplicationDbContext _context;
    private readonly IHubContext<RideHub> _hubContext;
    private readonly IHubContext<UniversityBusHub> _busHubContext;

    public UniversityBusService(
        ApplicationDbContext context, 
        IHubContext<RideHub> hubContext,
        IHubContext<UniversityBusHub> busHubContext)
    {
        _context = context;
        _hubContext = hubContext;
        _busHubContext = busHubContext;
    }

    public async Task<Result<List<UniversityBusDto>>> GetBusesByUniversityAsync(Guid universityId, string? routeName = null)
    {
        var query = _context.UniversityBuses
            .AsNoTracking()
            .Include(b => b.User)
            .Where(b => b.UniversityId == universityId && b.IsActive);

        if (!string.IsNullOrWhiteSpace(routeName))
        {
            var trimmedRoute = routeName.Trim().ToLower();
            query = query.Where(b => b.RouteName != null && b.RouteName.ToLower() == trimmedRoute);
        }

        var buses = await query.OrderBy(b => b.Name).ToListAsync();
        var result = buses.Select(MapToDto).ToList();
        return Result<List<UniversityBusDto>>.Ok(result);
    }

    public async Task<Result<UniversityBusDto>> GetBusByIdAsync(Guid busId)
    {
        var bus = await _context.UniversityBuses
            .AsNoTracking()
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == busId && b.IsActive);

        if (bus == null)
            return Result<UniversityBusDto>.Fail("Bus universitario no encontrado.");

        return Result<UniversityBusDto>.Ok(MapToDto(bus));
    }

    public async Task<Result<UniversityBusDto>> StartSharingLocationAsync(Guid busId, Guid driverUserId, StartSharingBusLocationDto? dto = null)
    {
        var bus = await _context.UniversityBuses
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == busId && b.IsActive);

        if (bus == null)
            return Result<UniversityBusDto>.Fail("Bus universitario no encontrado.");

        if (bus.IsSharingLocation && bus.UserId.HasValue && bus.UserId != driverUserId)
        {
            var currentDriver = await _context.Users.FindAsync(bus.UserId.Value);
            return Result<UniversityBusDto>.Fail($"Este bus ya está siendo conducido actualmente por {currentDriver?.FirstName}.");
        }

        bus.IsSharingLocation = true;
        bus.UserId = driverUserId;
        bus.LastLocationUpdate = DateTime.UtcNow;

        if (dto != null)
        {
            if (!string.IsNullOrWhiteSpace(dto.RouteName))
                bus.RouteName = dto.RouteName.Trim();
            if (!string.IsNullOrWhiteSpace(dto.RouteDestination))
                bus.RouteDestination = dto.RouteDestination.Trim();
        }

        await _context.SaveChangesAsync();

        var driver = await _context.Users.FindAsync(driverUserId);
        var driverName = driver != null ? $"{driver.FirstName} {driver.LastName}".Trim() : "Conductor";

        // Notificar en tiempo real a todos los estudiantes de la universidad
        var groupName = UniversityBusHub.GetUniversityBusesGroupName(bus.UniversityId);
        var routeLabel = !string.IsNullOrWhiteSpace(bus.RouteName) ? $" ({bus.RouteName})" : "";
        var statusEvent = new BusStatusUpdatedEvent
        {
            BusId = bus.Id,
            BusName = bus.Name,
            RouteName = bus.RouteName,
            RouteDestination = bus.RouteDestination,
            IsSharingLocation = true,
            DriverName = driverName,
            Message = $"El {bus.Name}{routeLabel} ha comenzado su recorrido y está transmitiendo ubicación en vivo.",
            UpdatedAt = DateTime.UtcNow
        };
        await _hubContext.Clients.Group(groupName).SendAsync("BusStatusUpdated", statusEvent);
        await _busHubContext.Clients.Group(groupName).SendAsync("BusStatusUpdated", statusEvent);

        if (!string.IsNullOrWhiteSpace(bus.RouteName))
        {
            var routeGroupName = UniversityBusHub.GetUniversityBusRouteGroupName(bus.UniversityId, bus.RouteName);
            await _hubContext.Clients.Group(routeGroupName).SendAsync("BusStatusUpdated", statusEvent);
            await _busHubContext.Clients.Group(routeGroupName).SendAsync("BusStatusUpdated", statusEvent);
        }

        return Result<UniversityBusDto>.Ok(MapToDto(bus));
    }

    public async Task<Result<UniversityBusDto>> StopSharingLocationAsync(Guid busId, Guid driverUserId)
    {
        var bus = await _context.UniversityBuses
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == busId && b.IsActive);

        if (bus == null)
            return Result<UniversityBusDto>.Fail("Bus universitario no encontrado.");

        bus.IsSharingLocation = false;
        bus.UserId = null;
        await _context.SaveChangesAsync();

        var groupName = UniversityBusHub.GetUniversityBusesGroupName(bus.UniversityId);
        var routeLabel = !string.IsNullOrWhiteSpace(bus.RouteName) ? $" ({bus.RouteName})" : "";
        var stopEvent = new BusStatusUpdatedEvent
        {
            BusId = bus.Id,
            BusName = bus.Name,
            RouteName = bus.RouteName,
            RouteDestination = bus.RouteDestination,
            IsSharingLocation = false,
            DriverName = null,
            Message = $"El {bus.Name}{routeLabel} ha finalizado su jornada.",
            UpdatedAt = DateTime.UtcNow
        };
        await _hubContext.Clients.Group(groupName).SendAsync("BusStatusUpdated", stopEvent);
        await _busHubContext.Clients.Group(groupName).SendAsync("BusStatusUpdated", stopEvent);

        if (!string.IsNullOrWhiteSpace(bus.RouteName))
        {
            var routeGroupName = UniversityBusHub.GetUniversityBusRouteGroupName(bus.UniversityId, bus.RouteName);
            await _hubContext.Clients.Group(routeGroupName).SendAsync("BusStatusUpdated", stopEvent);
            await _busHubContext.Clients.Group(routeGroupName).SendAsync("BusStatusUpdated", stopEvent);
        }

        return Result<UniversityBusDto>.Ok(MapToDto(bus));
    }

    public async Task<Result<bool>> UpdateLocationAsync(Guid busId, Guid driverUserId, UpdateBusLocationDto dto)
    {
        var bus = await _context.UniversityBuses
            .FirstOrDefaultAsync(b => b.Id == busId && b.IsActive);

        if (bus == null)
            return Result<bool>.Fail("Bus universitario no encontrado.");

        bus.CurrentLatitude = dto.Latitude;
        bus.CurrentLongitude = dto.Longitude;
        bus.LastLocationUpdate = DateTime.UtcNow;
        bus.IsSharingLocation = true;
        bus.UserId = driverUserId;

        await _context.SaveChangesAsync();

        // Emitir ping de coordenadas por SignalR a todos los estudiantes de la universidad
        var groupName = UniversityBusHub.GetUniversityBusesGroupName(bus.UniversityId);
        var locationEvent = new BusLocationUpdatedEvent
        {
            BusId = bus.Id,
            BusName = bus.Name,
            RouteName = bus.RouteName,
            RouteDestination = bus.RouteDestination,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            Heading = dto.Heading,
            Speed = dto.Speed,
            UpdatedAt = bus.LastLocationUpdate.Value
        };
        await _hubContext.Clients.Group(groupName).SendAsync("BusLocationUpdated", locationEvent);
        await _busHubContext.Clients.Group(groupName).SendAsync("BusLocationUpdated", locationEvent);

        if (!string.IsNullOrWhiteSpace(bus.RouteName))
        {
            var routeGroupName = UniversityBusHub.GetUniversityBusRouteGroupName(bus.UniversityId, bus.RouteName);
            await _hubContext.Clients.Group(routeGroupName).SendAsync("BusLocationUpdated", locationEvent);
            await _busHubContext.Clients.Group(routeGroupName).SendAsync("BusLocationUpdated", locationEvent);
        }

        return Result<bool>.Ok(true);
    }

    public async Task<Result<UniversityBusDto>> CreateBusAsync(Guid universityId, CreateUniversityBusDto dto)
    {
        var bus = new UniversityBus
        {
            UniversityId = universityId,
            Name = dto.Name.Trim(),
            RouteName = dto.RouteName?.Trim(),
            RouteDestination = dto.RouteDestination?.Trim(),
            RouteNotes = dto.RouteNotes?.Trim(),
            ScheduleNotes = dto.ScheduleNotes?.Trim(),
            IsActive = true,
            IsSharingLocation = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.UniversityBuses.Add(bus);
        await _context.SaveChangesAsync();

        return Result<UniversityBusDto>.Ok(MapToDto(bus));
    }

    public async Task<Result<UniversityBusDto>> UpdateBusAsync(Guid busId, UpdateUniversityBusDto dto)
    {
        var bus = await _context.UniversityBuses
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == busId && b.IsActive);

        if (bus == null)
            return Result<UniversityBusDto>.Fail("Bus universitario no encontrado.");

        if (!string.IsNullOrWhiteSpace(dto.Name))
            bus.Name = dto.Name.Trim();

        if (dto.RouteName != null)
            bus.RouteName = string.IsNullOrWhiteSpace(dto.RouteName) ? null : dto.RouteName.Trim();

        if (dto.RouteDestination != null)
            bus.RouteDestination = string.IsNullOrWhiteSpace(dto.RouteDestination) ? null : dto.RouteDestination.Trim();

        if (dto.RouteNotes != null)
            bus.RouteNotes = dto.RouteNotes.Trim();

        if (dto.ScheduleNotes != null)
            bus.ScheduleNotes = dto.ScheduleNotes.Trim();

        bus.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Result<UniversityBusDto>.Ok(MapToDto(bus));
    }

    public async Task<Result<bool>> DeleteBusAsync(Guid busId)
    {
        var bus = await _context.UniversityBuses.FirstOrDefaultAsync(b => b.Id == busId);
        if (bus == null)
            return Result<bool>.Fail("Bus universitario no encontrado.");

        bus.IsActive = false;
        bus.IsSharingLocation = false;
        bus.UserId = null;
        bus.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> UpdateUserRolesAsync(Guid targetUserId, UpdateUserRolesDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == targetUserId);
        if (user == null)
            return Result<bool>.Fail("Usuario no encontrado.");

        if (dto.IsAdmin.HasValue)
            user.IsAdmin = dto.IsAdmin.Value;

        if (dto.IsBusDriver.HasValue)
            user.IsBusDriver = dto.IsBusDriver.Value;

        if (dto.IsDriver.HasValue)
            user.IsDriver = dto.IsDriver.Value;

        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Result<bool>.Ok(true);
    }

    private static UniversityBusDto MapToDto(UniversityBus bus)
    {
        return new UniversityBusDto
        {
            Id = bus.Id,
            Name = bus.Name,
            RouteName = bus.RouteName,
            RouteDestination = bus.RouteDestination,
            IsSharingLocation = bus.IsSharingLocation,
            CurrentLatitude = bus.CurrentLatitude,
            CurrentLongitude = bus.CurrentLongitude,
            LastLocationUpdate = bus.LastLocationUpdate,
            RouteNotes = bus.RouteNotes,
            ScheduleNotes = bus.ScheduleNotes,
            UserId = bus.UserId,
            DriverName = bus.User != null ? $"{bus.User.FirstName} {bus.User.LastName}".Trim() : null,
            DriverPhoneNumber = bus.User?.PhoneNumber
        };
    }
}
