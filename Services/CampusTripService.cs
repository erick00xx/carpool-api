using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Hubs;
using CarpoolApi.Models;
using CarpoolApi.Services.Interfaces;
using CarpoolApi.Shared;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class CampusTripService : ICampusTripService
{
    private readonly ApplicationDbContext _context;
    private readonly IHubContext<RideHub> _hubContext;
    private readonly IHubContext<CampusTripHub> _campusTripHubContext;

    public CampusTripService(
        ApplicationDbContext context, 
        IHubContext<RideHub> hubContext,
        IHubContext<CampusTripHub> campusTripHubContext)
    {
        _context = context;
        _hubContext = hubContext;
        _campusTripHubContext = campusTripHubContext;
    }

    // =========================================================================
    // FLUJO IDA: CALLE -> U (ToUniversity)
    // =========================================================================

    public async Task<Result<CampusTripPassengerDto>> CreatePassengerRequestAsync(
        Guid userId, 
        Guid universityId, 
        CreatePassengerRequestDto dto)
    {
        var hasActivePassengerRequest = await _context.CampusTripPassengers
            .AnyAsync(p => p.PassengerUserId == userId 
                && (p.Status == CampusTripPassengerStatus.Waiting || p.Status == CampusTripPassengerStatus.Accepted));

        if (hasActivePassengerRequest)
            return Result<CampusTripPassengerDto>.Fail("Ya tienes una solicitud de viaje activa.");

        var hasActiveDriverTrip = await _context.CampusTrips
            .AnyAsync(t => t.DriverUserId == userId 
                && (t.Status == CampusTripStatus.Open || t.Status == CampusTripStatus.InProgress));

        if (hasActiveDriverTrip)
            return Result<CampusTripPassengerDto>.Fail("Tienes un viaje como conductor en curso. No puedes solicitar viaje como pasajero.");

        var request = new CampusTripPassenger
        {
            UniversityId = universityId,
            PassengerUserId = userId,
            Direction = "ToUniversity",
            Status = CampusTripPassengerStatus.Waiting,
            Latitude = dto.PickupLatitude,
            Longitude = dto.PickupLongitude,
            PickupReference = dto.PickupReference,
            CreatedAt = DateTime.UtcNow
        };

        _context.CampusTripPassengers.Add(request);
        await _context.SaveChangesAsync();

        var user = await _context.Users.FindAsync(userId);

        return Result<CampusTripPassengerDto>.Ok(new CampusTripPassengerDto
        {
            CampusTripPassengerId = request.Id,
            CampusTripId = request.CampusTripId,
            PassengerUserId = request.PassengerUserId,
            PassengerName = $"{user?.FirstName} {user?.LastName}".Trim(),
            PassengerPhoneNumber = user?.PhoneNumber,
            Status = request.Status,
            PickupLatitude = request.Latitude,
            PickupLongitude = request.Longitude,
            PickupReference = request.PickupReference,
            JoinedAt = request.CreatedAt
        });
    }

    public async Task<Result<List<NearbyPassengerDto>>> GetNearbyWaitingPassengersAsync(
        Guid universityId, 
        NearbyPassengerFilterDto filter)
    {
        var minTime = DateTime.UtcNow.AddMinutes(-30);
        var waitingPassengers = await _context.CampusTripPassengers
            .AsNoTracking()
            .Include(p => p.PassengerUser)
            .Where(p => p.UniversityId == universityId 
                && p.Direction == "ToUniversity" 
                && p.Status == CampusTripPassengerStatus.Waiting 
                && p.CreatedAt >= minTime)
            .ToListAsync();

        var result = waitingPassengers
            .Select(p => new
            {
                Passenger = p,
                Distance = CalculateDistanceMeters(filter.CurrentLatitude, filter.CurrentLongitude, p.Latitude, p.Longitude)
            })
            .Where(x => x.Distance <= filter.RadiusMeters)
            .OrderBy(x => x.Distance)
            .Select(x => new NearbyPassengerDto
            {
                CampusTripPassengerId = x.Passenger.Id,
                PassengerUserId = x.Passenger.PassengerUserId,
                PassengerName = $"{x.Passenger.PassengerUser.FirstName} {x.Passenger.PassengerUser.LastName}".Trim(),
                PassengerPhoneNumber = x.Passenger.PassengerUser.PhoneNumber,
                PickupLatitude = x.Passenger.Latitude,
                PickupLongitude = x.Passenger.Longitude,
                PickupReference = x.Passenger.PickupReference,
                DistanceMeters = Math.Round(x.Distance, 1),
                CreatedAt = x.Passenger.CreatedAt
            })
            .ToList();

        return Result<List<NearbyPassengerDto>>.Ok(result);
    }

    public async Task<Result<CampusTripDetailDto>> AcceptPassengerAsync(
        Guid campusTripPassengerId, 
        Guid driverUserId, 
        Guid universityId)
    {
        var passengerRequest = await _context.CampusTripPassengers
            .Include(p => p.PassengerUser)
            .FirstOrDefaultAsync(p => p.Id == campusTripPassengerId);

        if (passengerRequest == null)
            return Result<CampusTripDetailDto>.Fail("La solicitud del pasajero no fue encontrada.");

        if (passengerRequest.Status != CampusTripPassengerStatus.Waiting)
            return Result<CampusTripDetailDto>.Fail("La solicitud ya no está disponible o ya fue tomada por otro conductor.");

        if (passengerRequest.PassengerUserId == driverUserId)
            return Result<CampusTripDetailDto>.Fail("No puedes aceptar tu propia solicitud.");

        // Buscar si el conductor ya tiene un viaje activo de ida (ToUniversity)
        var trip = await _context.CampusTrips
            .Include(t => t.Passengers)
                .ThenInclude(p => p.PassengerUser)
            .Include(t => t.Vehicle)
            .Include(t => t.DriverUser)
            .FirstOrDefaultAsync(t => t.DriverUserId == driverUserId 
                && t.Direction == "ToUniversity" 
                && t.Status == CampusTripStatus.Open);

        // Si no tiene viaje activo de ida, creamos uno nuevo
        if (trip == null)
        {
            var vehicle = await _context.Vehicles
                .FirstOrDefaultAsync(v => v.Driver.UserId == driverUserId && v.IsActive);

            trip = new CampusTrip
            {
                UniversityId = universityId,
                DriverUserId = driverUserId,
                VehicleId = vehicle?.Id,
                Direction = "ToUniversity",
                Status = CampusTripStatus.Open,
                TotalSeats = 4,
                AvailableSeats = 4,
                DestinationAddress = "Campus UPT",
                CreatedAt = DateTime.UtcNow
            };

            _context.CampusTrips.Add(trip);
            await _context.SaveChangesAsync();
        }

        if (trip.AvailableSeats <= 0)
            return Result<CampusTripDetailDto>.Fail("Ya no te quedan asientos disponibles en tu auto.");

        passengerRequest.CampusTripId = trip.Id;
        passengerRequest.Status = CampusTripPassengerStatus.Accepted;
        passengerRequest.JoinedAt = DateTime.UtcNow;

        trip.AvailableSeats--;
        await _context.SaveChangesAsync();

        // Notificar al pasajero en tiempo real por SignalR
        var driver = await _context.Users.FindAsync(driverUserId);
        var activeVehicle = trip.Vehicle ?? await _context.Vehicles.FirstOrDefaultAsync(v => v.Driver.UserId == driverUserId && v.IsActive);

        await _hubContext.Clients.User(passengerRequest.PassengerUserId.ToString())
            .SendAsync("CampusPassengerAccepted", new CampusPassengerAcceptedEvent
            {
                CampusTripId = trip.Id,
                CampusTripPassengerId = passengerRequest.Id,
                DriverName = $"{driver?.FirstName} {driver?.LastName}".Trim(),
                DriverPhoneNumber = driver?.PhoneNumber,
                VehicleInfo = activeVehicle != null ? $"{activeVehicle.Brand} {activeVehicle.Model}".Trim() : "Vehículo particular",
                VehiclePlate = activeVehicle?.PlateNumber ?? string.Empty,
                VehicleColor = activeVehicle?.Color ?? string.Empty,
                OriginLatitude = trip.OriginLatitude,
                OriginLongitude = trip.OriginLongitude,
                OriginReference = trip.OriginReference,
                AvailableSeatsRemaining = trip.AvailableSeats,
                Message = $"{driver?.FirstName} va en camino a recogerte."
            });

        return await GetTripDetailInternalAsync(trip.Id);
    }

    // =========================================================================
    // FLUJO VUELTA: U -> ZONA/CASA (FromUniversity)
    // =========================================================================

    public async Task<Result<CampusTripDetailDto>> CreateDriverOfferAsync(
        Guid driverUserId, 
        Guid universityId, 
        CreateDriverOfferDto dto)
    {
        var hasActiveDriverTrip = await _context.CampusTrips
            .AnyAsync(t => t.DriverUserId == driverUserId 
                && (t.Status == CampusTripStatus.Open || t.Status == CampusTripStatus.InProgress));

        if (hasActiveDriverTrip)
            return Result<CampusTripDetailDto>.Fail("Ya tienes un viaje activo como conductor.");

        var vehicle = dto.VehicleId.HasValue 
            ? await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == dto.VehicleId.Value && v.IsActive)
            : await _context.Vehicles.FirstOrDefaultAsync(v => v.Driver.UserId == driverUserId && v.IsActive);

        var trip = new CampusTrip
        {
            UniversityId = universityId,
            DriverUserId = driverUserId,
            VehicleId = vehicle?.Id,
            Direction = "FromUniversity",
            Status = CampusTripStatus.Open,
            TotalSeats = dto.AvailableSeats,
            AvailableSeats = dto.AvailableSeats,
            OriginLatitude = dto.OriginLatitude,
            OriginLongitude = dto.OriginLongitude,
            OriginReference = dto.OriginReference,
            DestinationLatitude = dto.DestinationLatitude,
            DestinationLongitude = dto.DestinationLongitude,
            DestinationAddress = dto.DestinationAddress,
            RouteNotes = dto.RouteNotes,
            CreatedAt = DateTime.UtcNow
        };

        _context.CampusTrips.Add(trip);
        await _context.SaveChangesAsync();

        return await GetTripDetailInternalAsync(trip.Id);
    }

    public async Task<Result<List<AvailableDriverTripDto>>> GetAvailableDriverOffersAsync(Guid universityId)
    {
        var minTime = DateTime.UtcNow.AddMinutes(-60);
        var trips = await _context.CampusTrips
            .AsNoTracking()
            .Include(t => t.DriverUser)
            .Include(t => t.Vehicle)
            .Where(t => t.UniversityId == universityId 
                && t.Direction == "FromUniversity" 
                && t.Status == CampusTripStatus.Open 
                && t.AvailableSeats > 0 
                && t.CreatedAt >= minTime)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        var result = trips.Select(t => new AvailableDriverTripDto
        {
            CampusTripId = t.Id,
            DriverUserId = t.DriverUserId ?? Guid.Empty,
            DriverName = t.DriverUser != null ? $"{t.DriverUser.FirstName} {t.DriverUser.LastName}".Trim() : "Conductor",
            DriverPhoneNumber = t.DriverUser?.PhoneNumber,
            VehicleInfo = t.Vehicle != null ? $"{t.Vehicle.Brand} {t.Vehicle.Model}".Trim() : "Vehículo particular",
            VehiclePlate = t.Vehicle?.PlateNumber ?? string.Empty,
            VehicleColor = t.Vehicle?.Color ?? string.Empty,
            OriginLatitude = t.OriginLatitude,
            OriginLongitude = t.OriginLongitude,
            OriginReference = t.OriginReference,
            DestinationAddress = t.DestinationAddress,
            RouteNotes = t.RouteNotes,
            TotalSeats = t.TotalSeats,
            AvailableSeats = t.AvailableSeats,
            CreatedAt = t.CreatedAt
        }).ToList();

        return Result<List<AvailableDriverTripDto>>.Ok(result);
    }

    public async Task<Result<CampusTripPassengerDto>> RequestJoinTripAsync(
        Guid campusTripId, 
        Guid passengerUserId, 
        Guid universityId, 
        JoinTripRequestDto dto)
    {
        var trip = await _context.CampusTrips
            .Include(t => t.DriverUser)
            .FirstOrDefaultAsync(t => t.Id == campusTripId && t.Status == CampusTripStatus.Open);

        if (trip == null)
            return Result<CampusTripPassengerDto>.Fail("El viaje solicitado no existe o ya no está disponible.");

        if (trip.DriverUserId == passengerUserId)
            return Result<CampusTripPassengerDto>.Fail("No puedes unirte a tu propio viaje.");

        if (trip.AvailableSeats <= 0)
            return Result<CampusTripPassengerDto>.Fail("El auto ya no tiene asientos disponibles.");

        var alreadyRequested = await _context.CampusTripPassengers
            .AnyAsync(p => p.CampusTripId == campusTripId 
                && p.PassengerUserId == passengerUserId 
                && (p.Status == CampusTripPassengerStatus.Waiting || p.Status == CampusTripPassengerStatus.Accepted));

        if (alreadyRequested)
            return Result<CampusTripPassengerDto>.Fail("Ya has solicitado unirte a este viaje.");

        var passengerRequest = new CampusTripPassenger
        {
            CampusTripId = trip.Id,
            UniversityId = universityId,
            PassengerUserId = passengerUserId,
            Direction = "FromUniversity",
            Status = CampusTripPassengerStatus.Waiting,
            Latitude = dto.PickupLatitude ?? 0,
            Longitude = dto.PickupLongitude ?? 0,
            DropoffReference = dto.DropoffReference,
            CreatedAt = DateTime.UtcNow
        };

        _context.CampusTripPassengers.Add(passengerRequest);
        await _context.SaveChangesAsync();

        var passenger = await _context.Users.FindAsync(passengerUserId);

        if (trip.DriverUserId.HasValue)
        {
            await _hubContext.Clients.User(trip.DriverUserId.Value.ToString())
                .SendAsync("CampusJoinRequested", new CampusJoinRequestedEvent
                {
                    CampusTripId = trip.Id,
                    CampusTripPassengerId = passengerRequest.Id,
                    PassengerUserId = passengerUserId,
                    PassengerName = $"{passenger?.FirstName} {passenger?.LastName}".Trim(),
                    DropoffReference = dto.DropoffReference,
                    RequestedAt = DateTime.UtcNow
                });
        }

        return Result<CampusTripPassengerDto>.Ok(new CampusTripPassengerDto
        {
            CampusTripPassengerId = passengerRequest.Id,
            CampusTripId = passengerRequest.CampusTripId,
            PassengerUserId = passengerRequest.PassengerUserId,
            PassengerName = $"{passenger?.FirstName} {passenger?.LastName}".Trim(),
            PassengerPhoneNumber = passenger?.PhoneNumber,
            Status = passengerRequest.Status,
            PickupLatitude = passengerRequest.Latitude,
            PickupLongitude = passengerRequest.Longitude,
            DropoffReference = passengerRequest.DropoffReference,
            JoinedAt = passengerRequest.CreatedAt
        });
    }

    public async Task<Result<bool>> RespondJoinRequestAsync(
        Guid campusTripId, 
        Guid campusTripPassengerId, 
        Guid driverUserId, 
        RespondJoinRequestDto dto)
    {
        var trip = await _context.CampusTrips
            .Include(t => t.Vehicle)
            .Include(t => t.DriverUser)
            .FirstOrDefaultAsync(t => t.Id == campusTripId && t.DriverUserId == driverUserId);

        if (trip == null)
            return Result<bool>.Fail("Viaje no encontrado o no eres el conductor autorizado.");

        var passengerRequest = await _context.CampusTripPassengers
            .Include(p => p.PassengerUser)
            .FirstOrDefaultAsync(p => p.Id == campusTripPassengerId && p.CampusTripId == campusTripId);

        if (passengerRequest == null)
            return Result<bool>.Fail("Solicitud de pasajero no encontrada.");

        if (passengerRequest.Status != CampusTripPassengerStatus.Waiting)
            return Result<bool>.Fail("Esta solicitud ya fue atendida previamente.");

        if (dto.Accept)
        {
            if (trip.AvailableSeats <= 0)
                return Result<bool>.Fail("No te quedan asientos disponibles en el auto.");

            passengerRequest.Status = CampusTripPassengerStatus.Accepted;
            passengerRequest.JoinedAt = DateTime.UtcNow;
            trip.AvailableSeats--;

            await _context.SaveChangesAsync();

            await _hubContext.Clients.User(passengerRequest.PassengerUserId.ToString())
                .SendAsync("CampusPassengerAccepted", new CampusPassengerAcceptedEvent
                {
                    CampusTripId = trip.Id,
                    CampusTripPassengerId = passengerRequest.Id,
                    DriverName = $"{trip.DriverUser?.FirstName} {trip.DriverUser?.LastName}".Trim(),
                    DriverPhoneNumber = trip.DriverUser?.PhoneNumber,
                    VehicleInfo = trip.Vehicle != null ? $"{trip.Vehicle.Brand} {trip.Vehicle.Model}".Trim() : "Vehículo particular",
                    VehiclePlate = trip.Vehicle?.PlateNumber ?? string.Empty,
                    VehicleColor = trip.Vehicle?.Color ?? string.Empty,
                    OriginLatitude = trip.OriginLatitude,
                    OriginLongitude = trip.OriginLongitude,
                    OriginReference = trip.OriginReference,
                    AvailableSeatsRemaining = trip.AvailableSeats,
                    Message = "¡El conductor aceptó llevarte! Coordina el punto de encuentro en el campus."
                });
        }
        else
        {
            passengerRequest.Status = CampusTripPassengerStatus.Rejected;
            passengerRequest.CancellationReason = dto.RejectionReason ?? "Ruta no compatible con el trayecto del conductor";
            await _context.SaveChangesAsync();

            await _hubContext.Clients.User(passengerRequest.PassengerUserId.ToString())
                .SendAsync("CampusPassengerRejected", new CampusPassengerRejectedEvent
                {
                    CampusTripId = trip.Id,
                    Reason = passengerRequest.CancellationReason,
                    Message = "El conductor no podrá llevarte en esta ocasión (ruta no compatible)."
                });
        }

        return Result<bool>.Ok(true);
    }

    // =========================================================================
    // CICLO DE VIDA DEL VIAJE
    // =========================================================================

    public async Task<Result<bool>> StartTripAsync(Guid campusTripId, Guid driverUserId)
    {
        var trip = await _context.CampusTrips
            .Include(t => t.Passengers)
            .FirstOrDefaultAsync(t => t.Id == campusTripId && t.DriverUserId == driverUserId);

        if (trip == null)
            return Result<bool>.Fail("Viaje no encontrado o no eres el conductor.");

        if (trip.Status != CampusTripStatus.Open)
            return Result<bool>.Fail("El viaje no está en estado disponible para iniciar.");

        trip.Status = CampusTripStatus.InProgress;
        trip.StartedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var groupName = RideHub.GetCampusTripGroupName(campusTripId);
        await _hubContext.Clients.Group(groupName).SendAsync("CampusTripStarted", new CampusTripStartedEvent
        {
            CampusTripId = trip.Id,
            StartedAt = trip.StartedAt.Value,
            Message = "El auto ha iniciado el recorrido."
        });

        foreach (var p in trip.Passengers.Where(p => p.Status == CampusTripPassengerStatus.Accepted))
        {
            await _hubContext.Clients.User(p.PassengerUserId.ToString())
                .SendAsync("CampusTripStarted", new CampusTripStartedEvent
                {
                    CampusTripId = trip.Id,
                    StartedAt = trip.StartedAt.Value,
                    Message = "El auto ha iniciado el recorrido hacia el destino."
                });
        }

        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> CompleteTripAsync(Guid campusTripId, Guid driverUserId)
    {
        var trip = await _context.CampusTrips
            .Include(t => t.Passengers)
            .FirstOrDefaultAsync(t => t.Id == campusTripId && t.DriverUserId == driverUserId);

        if (trip == null)
            return Result<bool>.Fail("Viaje no encontrado o no eres el conductor.");

        if (trip.Status != CampusTripStatus.InProgress && trip.Status != CampusTripStatus.Open)
            return Result<bool>.Fail("El viaje no se encuentra activo.");

        trip.Status = CampusTripStatus.Completed;
        trip.CompletedAt = DateTime.UtcNow;

        foreach (var p in trip.Passengers.Where(p => p.Status == CampusTripPassengerStatus.Accepted))
        {
            p.Status = CampusTripPassengerStatus.Completed;
        }

        await _context.SaveChangesAsync();

        var groupName = RideHub.GetCampusTripGroupName(campusTripId);
        await _hubContext.Clients.Group(groupName).SendAsync("CampusTripCompleted", new CampusTripCompletedEvent
        {
            CampusTripId = trip.Id,
            CompletedAt = trip.CompletedAt.Value,
            Message = "¡Han llegado al destino! Viaje finalizado con éxito."
        });

        foreach (var p in trip.Passengers.Where(p => p.Status == CampusTripPassengerStatus.Completed))
        {
            await _hubContext.Clients.User(p.PassengerUserId.ToString())
                .SendAsync("CampusTripCompleted", new CampusTripCompletedEvent
                {
                    CampusTripId = trip.Id,
                    CompletedAt = trip.CompletedAt.Value,
                    Message = "¡Has llegado a tu destino! Gracias por compartir movilidad."
                });
        }

        return Result<bool>.Ok(true);
    }

    // =========================================================================
    // CANCELACIONES BILATERALES
    // =========================================================================

    public async Task<Result<bool>> PassengerCancelAsync(Guid userId, CancelTripDto dto)
    {
        var activeRequest = await _context.CampusTripPassengers
            .Include(p => p.PassengerUser)
            .Include(p => p.CampusTrip)
            .Where(p => p.PassengerUserId == userId 
                && (p.Status == CampusTripPassengerStatus.Waiting || p.Status == CampusTripPassengerStatus.Accepted))
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync();

        if (activeRequest == null)
            return Result<bool>.Fail("No tienes ninguna solicitud o viaje activo para cancelar.");

        var wasAccepted = activeRequest.Status == CampusTripPassengerStatus.Accepted;
        activeRequest.Status = CampusTripPassengerStatus.Cancelled;
        activeRequest.CancelledAt = DateTime.UtcNow;
        activeRequest.CancellationReason = dto.Reason ?? "Cancelado por el propio pasajero";

        if (wasAccepted && activeRequest.CampusTrip != null)
        {
            activeRequest.CampusTrip.AvailableSeats = Math.Min(
                activeRequest.CampusTrip.TotalSeats, 
                activeRequest.CampusTrip.AvailableSeats + 1);

            if (activeRequest.CampusTrip.DriverUserId.HasValue)
            {
                await _hubContext.Clients.User(activeRequest.CampusTrip.DriverUserId.Value.ToString())
                    .SendAsync("CampusPassengerCancelled", new CampusPassengerCancelledEvent
                    {
                        CampusTripId = activeRequest.CampusTrip.Id,
                        CampusTripPassengerId = activeRequest.Id,
                        PassengerName = $"{activeRequest.PassengerUser.FirstName} {activeRequest.PassengerUser.LastName}".Trim(),
                        Reason = activeRequest.CancellationReason,
                        AvailableSeatsNow = activeRequest.CampusTrip.AvailableSeats,
                        Message = $"{activeRequest.PassengerUser.FirstName} canceló su recojo. Tu asiento ha sido liberado."
                    });
            }
        }

        await _context.SaveChangesAsync();
        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> DriverCancelTripAsync(Guid campusTripId, Guid driverUserId, CancelTripDto dto)
    {
        var trip = await _context.CampusTrips
            .Include(t => t.DriverUser)
            .Include(t => t.Passengers)
                .ThenInclude(p => p.PassengerUser)
            .FirstOrDefaultAsync(t => t.Id == campusTripId && t.DriverUserId == driverUserId);

        if (trip == null)
            return Result<bool>.Fail("Viaje no encontrado o no eres el conductor.");

        if (trip.Status == CampusTripStatus.Completed || trip.Status == CampusTripStatus.Cancelled)
            return Result<bool>.Fail("El viaje ya se encuentra cerrado.");

        trip.Status = CampusTripStatus.Cancelled;
        trip.CompletedAt = DateTime.UtcNow;

        var driverName = trip.DriverUser != null ? $"{trip.DriverUser.FirstName} {trip.DriverUser.LastName}".Trim() : "El conductor";
        var reason = dto.Reason ?? "Cancelado por el conductor";

        foreach (var p in trip.Passengers.Where(p => p.Status == CampusTripPassengerStatus.Accepted || p.Status == CampusTripPassengerStatus.Waiting))
        {
            p.Status = CampusTripPassengerStatus.Cancelled;
            p.CancelledAt = DateTime.UtcNow;
            p.CancellationReason = reason;

            await _hubContext.Clients.User(p.PassengerUserId.ToString())
                .SendAsync("CampusTripCancelledByDriver", new CampusTripCancelledByDriverEvent
                {
                    CampusTripId = trip.Id,
                    DriverName = driverName,
                    Reason = reason,
                    Message = $"{driverName} ha cancelado el viaje. Puedes solicitar otro viaje libremente."
                });
        }

        await _context.SaveChangesAsync();
        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> DriverRemovePassengerAsync(
        Guid campusTripId, 
        Guid campusTripPassengerId, 
        Guid driverUserId, 
        CancelTripDto dto)
    {
        var trip = await _context.CampusTrips
            .Include(t => t.DriverUser)
            .FirstOrDefaultAsync(t => t.Id == campusTripId && t.DriverUserId == driverUserId);

        if (trip == null)
            return Result<bool>.Fail("Viaje no encontrado o no eres el conductor.");

        var passengerRequest = await _context.CampusTripPassengers
            .Include(p => p.PassengerUser)
            .FirstOrDefaultAsync(p => p.Id == campusTripPassengerId && p.CampusTripId == campusTripId);

        if (passengerRequest == null)
            return Result<bool>.Fail("El pasajero no pertenece a este viaje.");

        if (passengerRequest.Status != CampusTripPassengerStatus.Accepted)
            return Result<bool>.Fail("El pasajero no se encuentra en estado aceptado.");

        passengerRequest.Status = CampusTripPassengerStatus.Cancelled;
        passengerRequest.CancelledAt = DateTime.UtcNow;
        passengerRequest.CancellationReason = dto.Reason ?? "Retirado por el conductor (ej: no se presentó en el punto)";

        trip.AvailableSeats = Math.Min(trip.TotalSeats, trip.AvailableSeats + 1);
        await _context.SaveChangesAsync();

        await _hubContext.Clients.User(passengerRequest.PassengerUserId.ToString())
            .SendAsync("CampusTripCancelledByDriver", new CampusTripCancelledByDriverEvent
            {
                CampusTripId = trip.Id,
                DriverName = $"{trip.DriverUser?.FirstName} {trip.DriverUser?.LastName}".Trim(),
                Reason = passengerRequest.CancellationReason,
                Message = "El conductor ha cancelado tu recojo."
            });

        return Result<bool>.Ok(true);
    }

    // =========================================================================
    // CONSULTA DE ESTADO ACTIVO
    // =========================================================================

    public async Task<Result<MyActiveCampusTripDto>> GetMyActiveTripAsync(Guid userId)
    {
        // 1. Verificar si es conductor de un viaje activo
        var driverTrip = await _context.CampusTrips
            .AsNoTracking()
            .Include(t => t.DriverUser)
            .Include(t => t.Vehicle)
            .Include(t => t.Passengers)
                .ThenInclude(p => p.PassengerUser)
            .Where(t => t.DriverUserId == userId 
                && (t.Status == CampusTripStatus.Open || t.Status == CampusTripStatus.InProgress))
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync();

        if (driverTrip != null)
        {
            return Result<MyActiveCampusTripDto>.Ok(new MyActiveCampusTripDto
            {
                HasActiveTrip = true,
                Role = "Driver",
                ActiveCampusTrip = MapToTripDetailDto(driverTrip)
            });
        }

        // 2. Verificar si es pasajero de una solicitud activa
        var passengerRequest = await _context.CampusTripPassengers
            .AsNoTracking()
            .Include(p => p.PassengerUser)
            .Include(p => p.CampusTrip)
                .ThenInclude(t => t!.DriverUser)
            .Include(p => p.CampusTrip)
                .ThenInclude(t => t!.Vehicle)
            .Include(p => p.CampusTrip)
                .ThenInclude(t => t!.Passengers)
                    .ThenInclude(pp => pp.PassengerUser)
            .Where(p => p.PassengerUserId == userId 
                && (p.Status == CampusTripPassengerStatus.Waiting || p.Status == CampusTripPassengerStatus.Accepted))
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync();

        if (passengerRequest != null)
        {
            return Result<MyActiveCampusTripDto>.Ok(new MyActiveCampusTripDto
            {
                HasActiveTrip = true,
                Role = "Passenger",
                ActiveCampusTrip = passengerRequest.CampusTrip != null ? MapToTripDetailDto(passengerRequest.CampusTrip) : null,
                ActivePassenger = new CampusTripPassengerDto
                {
                    CampusTripPassengerId = passengerRequest.Id,
                    CampusTripId = passengerRequest.CampusTripId,
                    PassengerUserId = passengerRequest.PassengerUserId,
                    PassengerName = $"{passengerRequest.PassengerUser.FirstName} {passengerRequest.PassengerUser.LastName}".Trim(),
                    PassengerPhoneNumber = passengerRequest.PassengerUser.PhoneNumber,
                    Status = passengerRequest.Status,
                    PickupLatitude = passengerRequest.Latitude,
                    PickupLongitude = passengerRequest.Longitude,
                    PickupReference = passengerRequest.PickupReference,
                    DropoffReference = passengerRequest.DropoffReference,
                    JoinedAt = passengerRequest.JoinedAt ?? passengerRequest.CreatedAt
                }
            });
        }

        return Result<MyActiveCampusTripDto>.Ok(new MyActiveCampusTripDto
        {
            HasActiveTrip = false,
            Role = "None"
        });
    }

    // =========================================================================
    // MÉTODOS AUXILIARES
    // =========================================================================

    private async Task<Result<CampusTripDetailDto>> GetTripDetailInternalAsync(Guid campusTripId)
    {
        var trip = await _context.CampusTrips
            .AsNoTracking()
            .Include(t => t.DriverUser)
            .Include(t => t.Vehicle)
            .Include(t => t.Passengers)
                .ThenInclude(p => p.PassengerUser)
            .FirstOrDefaultAsync(t => t.Id == campusTripId);

        if (trip == null)
            return Result<CampusTripDetailDto>.Fail("Viaje no encontrado.");

        return Result<CampusTripDetailDto>.Ok(MapToTripDetailDto(trip));
    }

    private static CampusTripDetailDto MapToTripDetailDto(CampusTrip trip)
    {
        return new CampusTripDetailDto
        {
            CampusTripId = trip.Id,
            Direction = trip.Direction,
            Status = trip.Status,
            DriverUserId = trip.DriverUserId,
            DriverName = trip.DriverUser != null ? $"{trip.DriverUser.FirstName} {trip.DriverUser.LastName}".Trim() : null,
            DriverPhoneNumber = trip.DriverUser?.PhoneNumber,
            VehicleInfo = trip.Vehicle != null ? $"{trip.Vehicle.Brand} {trip.Vehicle.Model}".Trim() : null,
            VehiclePlate = trip.Vehicle?.PlateNumber,
            VehicleColor = trip.Vehicle?.Color,
            OriginLatitude = trip.OriginLatitude,
            OriginLongitude = trip.OriginLongitude,
            OriginReference = trip.OriginReference,
            DestinationAddress = trip.DestinationAddress,
            RouteNotes = trip.RouteNotes,
            TotalSeats = trip.TotalSeats,
            AvailableSeats = trip.AvailableSeats,
            StartedAt = trip.StartedAt,
            CompletedAt = trip.CompletedAt,
            CreatedAt = trip.CreatedAt,
            Passengers = trip.Passengers
                .Where(p => p.Status == CampusTripPassengerStatus.Accepted || p.Status == CampusTripPassengerStatus.Waiting)
                .Select(p => new CampusTripPassengerDto
                {
                    CampusTripPassengerId = p.Id,
                    CampusTripId = p.CampusTripId,
                    PassengerUserId = p.PassengerUserId,
                    PassengerName = $"{p.PassengerUser.FirstName} {p.PassengerUser.LastName}".Trim(),
                    PassengerPhoneNumber = p.PassengerUser.PhoneNumber,
                    Status = p.Status,
                    PickupLatitude = p.Latitude,
                    PickupLongitude = p.Longitude,
                    PickupReference = p.PickupReference,
                    DropoffReference = p.DropoffReference,
                    JoinedAt = p.JoinedAt ?? p.CreatedAt
                }).ToList()
        };
    }

    private static double CalculateDistanceMeters(double lat1, double lon1, double lat2, double lon2)
    {
        const double EarthRadiusMeters = 6371000;
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return EarthRadiusMeters * c;
    }

    private static double ToRadians(double angle) => angle * (Math.PI / 180);

    public async Task<Result<CampusTripLocationDto>> UpdateTripLocationAsync(Guid campusTripId, Guid driverUserId, UpdateCampusTripLocationDto dto)
    {
        var trip = await _context.CampusTrips
            .FirstOrDefaultAsync(t => t.Id == campusTripId && t.DriverUserId == driverUserId
                && (t.Status == CampusTripStatus.Open || t.Status == CampusTripStatus.InProgress));

        if (trip == null)
            return Result<CampusTripLocationDto>.Fail("No tienes un viaje universitario activo o no eres el conductor.");

        trip.CurrentLatitude = dto.Latitude;
        trip.CurrentLongitude = dto.Longitude;
        trip.LastLocationUpdate = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var locationEvent = new CampusTripLocationUpdatedEvent
        {
            CampusTripId = trip.Id,
            DriverUserId = driverUserId,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            Heading = dto.Heading,
            Speed = dto.Speed,
            UpdatedAt = trip.LastLocationUpdate.Value
        };

        var groupName = CampusTripHub.GetCampusTripGroupName(trip.Id);
        await _hubContext.Clients.Group(groupName).SendAsync("CampusTripLocationUpdated", locationEvent);
        await _campusTripHubContext.Clients.Group(groupName).SendAsync("CampusTripLocationUpdated", locationEvent);

        return Result<CampusTripLocationDto>.Ok(new CampusTripLocationDto
        {
            CampusTripId = trip.Id,
            DriverUserId = driverUserId,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            LastLocationUpdate = trip.LastLocationUpdate,
            Status = trip.Status.ToString()
        });
    }

    public async Task<Result<CampusTripLocationDto>> GetTripLocationAsync(Guid campusTripId)
    {
        var trip = await _context.CampusTrips
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == campusTripId);

        if (trip == null)
            return Result<CampusTripLocationDto>.Fail("Viaje no encontrado.");

        return Result<CampusTripLocationDto>.Ok(new CampusTripLocationDto
        {
            CampusTripId = trip.Id,
            DriverUserId = trip.DriverUserId,
            Latitude = trip.CurrentLatitude,
            Longitude = trip.CurrentLongitude,
            LastLocationUpdate = trip.LastLocationUpdate,
            Status = trip.Status.ToString()
        });
    }

    public async Task<PagedResult<IEnumerable<CampusTripListDto>>> GetCampusTripsAsync(CampusTripFilterDto filter)
    {
        var pageNumber = filter.PageNumber < 1 ? 1 : filter.PageNumber;
        var pageSize = filter.PageSize < 1 ? 10 : (filter.PageSize > 100 ? 100 : filter.PageSize);

        var query = _context.CampusTrips.AsNoTracking().AsQueryable();

        if (filter.Status.HasValue)
            query = query.Where(t => t.Status == filter.Status.Value);

        if (filter.UniversityId.HasValue)
            query = query.Where(t => t.UniversityId == filter.UniversityId.Value);

        if (!string.IsNullOrWhiteSpace(filter.Direction))
            query = query.Where(t => t.Direction == filter.Direction);

        if (filter.DriverUserId.HasValue)
            query = query.Where(t => t.DriverUserId == filter.DriverUserId.Value);

        if (filter.PassengerUserId.HasValue)
            query = query.Where(t => t.Passengers.Any(p => p.PassengerUserId == filter.PassengerUserId.Value));

        if (filter.StartDate.HasValue)
            query = query.Where(t => t.CreatedAt >= filter.StartDate.Value);

        if (filter.EndDate.HasValue)
            query = query.Where(t => t.CreatedAt <= filter.EndDate.Value);

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(t =>
                (t.OriginReference != null && t.OriginReference.ToLower().Contains(term)) ||
                (t.DestinationAddress != null && t.DestinationAddress.ToLower().Contains(term)) ||
                (t.DriverUser != null && (
                    t.DriverUser.FirstName.ToLower().Contains(term) ||
                    t.DriverUser.LastName.ToLower().Contains(term))) ||
                (t.Vehicle != null && t.Vehicle.PlateNumber.ToLower().Contains(term)));
        }

        query = filter.SortBy?.ToLower() switch
        {
            "status" => filter.SortDescending ? query.OrderByDescending(t => t.Status) : query.OrderBy(t => t.Status),
            "startedat" => filter.SortDescending ? query.OrderByDescending(t => t.StartedAt) : query.OrderBy(t => t.StartedAt),
            "completedat" => filter.SortDescending ? query.OrderByDescending(t => t.CompletedAt) : query.OrderBy(t => t.CompletedAt),
            _ => filter.SortDescending ? query.OrderByDescending(t => t.CreatedAt) : query.OrderBy(t => t.CreatedAt)
        };

        var totalRecords = await query.CountAsync();

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new CampusTripListDto
            {
                Id = t.Id,
                UniversityId = t.UniversityId,
                UniversityName = t.University.Name,
                Direction = t.Direction,
                Status = t.Status,
                DriverUserId = t.DriverUserId,
                DriverName = t.DriverUser != null ? $"{t.DriverUser.FirstName} {t.DriverUser.LastName}" : null,
                VehiclePlate = t.Vehicle != null ? t.Vehicle.PlateNumber : null,
                TotalSeats = t.TotalSeats,
                AvailableSeats = t.AvailableSeats,
                PassengerCount = t.Passengers.Count(p => p.Status == CampusTripPassengerStatus.Accepted || p.Status == CampusTripPassengerStatus.Completed),
                OriginReference = t.OriginReference,
                DestinationAddress = t.DestinationAddress,
                CreatedAt = t.CreatedAt,
                StartedAt = t.StartedAt,
                CompletedAt = t.CompletedAt
            })
            .ToListAsync();

        return PagedResult<IEnumerable<CampusTripListDto>>.Ok(items, pageNumber, pageSize, totalRecords);
    }

    public async Task<Result<CampusTripDetailDto>> GetCampusTripDetailAsync(Guid campusTripId)
    {
        return await GetTripDetailInternalAsync(campusTripId);
    }

    public async Task<PagedResult<IEnumerable<UserCampusTripHistoryItemDto>>> GetUserCampusTripHistoryAsync(Guid userId, UserCampusTripHistoryFilterDto filter)
    {
        var pageNumber = filter.PageNumber < 1 ? 1 : filter.PageNumber;
        var pageSize = filter.PageSize < 1 ? 10 : (filter.PageSize > 100 ? 100 : filter.PageSize);

        var query = _context.CampusTrips.AsNoTracking().AsQueryable();

        if (string.Equals(filter.Role, "Driver", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(t => t.DriverUserId == userId);
        }
        else if (string.Equals(filter.Role, "Passenger", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(t => t.Passengers.Any(p => p.PassengerUserId == userId));
        }
        else
        {
            query = query.Where(t => t.DriverUserId == userId || t.Passengers.Any(p => p.PassengerUserId == userId));
        }

        if (!string.IsNullOrWhiteSpace(filter.Direction))
            query = query.Where(t => t.Direction == filter.Direction);

        if (filter.Status.HasValue)
            query = query.Where(t => t.Status == filter.Status.Value);

        if (filter.StartDate.HasValue)
            query = query.Where(t => t.CreatedAt >= filter.StartDate.Value);

        if (filter.EndDate.HasValue)
            query = query.Where(t => t.CreatedAt <= filter.EndDate.Value);

        query = query.OrderByDescending(t => t.CreatedAt);

        var totalRecords = await query.CountAsync();

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new UserCampusTripHistoryItemDto
            {
                Id = t.Id,
                Direction = t.Direction,
                Status = t.Status,
                MyRole = t.DriverUserId == userId ? "Driver" : "Passenger",
                UniversityName = t.University.Name,
                DriverName = t.DriverUser != null ? $"{t.DriverUser.FirstName} {t.DriverUser.LastName}" : null,
                OriginReference = t.OriginReference,
                DestinationAddress = t.DestinationAddress,
                TotalSeats = t.TotalSeats,
                AvailableSeats = t.AvailableSeats,
                CreatedAt = t.CreatedAt,
                StartedAt = t.StartedAt,
                CompletedAt = t.CompletedAt
            })
            .ToListAsync();

        return PagedResult<IEnumerable<UserCampusTripHistoryItemDto>>.Ok(items, pageNumber, pageSize, totalRecords);
    }

    public async Task<Result<CampusTripDetailDto>> GetUserCampusTripHistoryDetailAsync(Guid userId, Guid campusTripId)
    {
        var participates = await _context.CampusTrips
            .AsNoTracking()
            .AnyAsync(t => t.Id == campusTripId && (t.DriverUserId == userId || t.Passengers.Any(p => p.PassengerUserId == userId)));

        if (!participates)
            return Result<CampusTripDetailDto>.Fail("Viaje colaborativo no encontrado o no pertenece a tu historial.");

        return await GetTripDetailInternalAsync(campusTripId);
    }

    public async Task<Result<CampusTripReportDto>> GetCampusTripsReportAsync(CampusTripReportFilterDto filter)
    {
        var query = _context.CampusTrips.AsNoTracking().AsQueryable();

        if (filter.UniversityId.HasValue)
            query = query.Where(t => t.UniversityId == filter.UniversityId.Value);

        if (!string.IsNullOrWhiteSpace(filter.Direction))
            query = query.Where(t => t.Direction == filter.Direction);

        if (filter.Status.HasValue)
            query = query.Where(t => t.Status == filter.Status.Value);

        if (filter.StartDate.HasValue)
            query = query.Where(t => t.CreatedAt >= filter.StartDate.Value);

        if (filter.EndDate.HasValue)
            query = query.Where(t => t.CreatedAt <= filter.EndDate.Value);

        var stats = await query
            .GroupBy(_ => 1)
            .Select(g => new CampusTripReportDto
            {
                TotalTrips = g.Count(),
                TotalOpen = g.Count(t => t.Status == CampusTripStatus.Open),
                TotalInProgress = g.Count(t => t.Status == CampusTripStatus.InProgress),
                TotalCompleted = g.Count(t => t.Status == CampusTripStatus.Completed),
                TotalCancelled = g.Count(t => t.Status == CampusTripStatus.Cancelled),
                TotalToUniversity = g.Count(t => t.Direction == "ToUniversity"),
                TotalFromUniversity = g.Count(t => t.Direction == "FromUniversity"),
                TotalSeatsOffered = g.Sum(t => t.TotalSeats),
                TotalPassengers = g.Sum(t => t.Passengers.Count(p => p.Status == CampusTripPassengerStatus.Accepted || p.Status == CampusTripPassengerStatus.Completed)),
                AveragePassengersPerTrip = g.Any()
                    ? g.Average(t => (double)t.Passengers.Count(p => p.Status == CampusTripPassengerStatus.Accepted || p.Status == CampusTripPassengerStatus.Completed))
                    : 0d
            })
            .FirstOrDefaultAsync();

        return Result<CampusTripReportDto>.Ok(stats ?? new CampusTripReportDto());
    }
}
