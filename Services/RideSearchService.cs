using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Hubs;
using CarpoolApi.Models;
using CarpoolApi.Shared;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class RideSearchService : IRideSearchService
{
    private readonly ApplicationDbContext _context;
    private readonly IHubContext<RideHub> _hubContext;

    public RideSearchService(ApplicationDbContext context, IHubContext<RideHub> hubContext)
    {
        _context = context;
        _hubContext = hubContext;
    }
    public async Task<Result<RideSearchResponse>> SearchRidesAsync(RideSearchDto request, Guid userId, Guid universityId)
    {
        var stopPoints = await _context.StopPoints.ToListAsync();

        // Stop point mas cercano a la ubicacion.
        var nearestStopPoint = stopPoints
            .Select(sp => new
            {
                StopPoint = sp,
                Distance = CalculateDistanceMeters(request.Latitude, request.Longitude, sp.Latitude, sp.Longitude)
            })
            .Where(x => x.Distance <= x.StopPoint.RadiusMeters) // Solo consideramos stop points dentro del radio
            .OrderBy(x => x.Distance)
            .FirstOrDefault();
        Console.WriteLine($"El stop point mas cercano es {nearestStopPoint?.StopPoint.Name} a una distancia de {nearestStopPoint?.Distance} metros.");

        if (nearestStopPoint == null)
            return Result<RideSearchResponse>.Fail("No estás lo suficientemente cerca de una parada.");

        var userHasActiveRide = await _context.RidePassengers
            .AnyAsync(rp => rp.UserId == userId && (rp.Ride.Status == RideStatus.WaitingForPassengers || rp.Ride.Status == RideStatus.SearchingDriver || rp.Ride.Status == RideStatus.DriverAssigned || rp.Ride.Status == RideStatus.InProgress));

        if (userHasActiveRide)
            return Result<RideSearchResponse>.Fail("Ya estás en un ride activo. No puedes unirte a otro ride hasta que el actual termine.");

        var candidateRides = await _context.Rides
            .AsNoTracking()
            .Where(r => r.OriginStopPointId == nearestStopPoint.StopPoint.Id
                && r.CurrentSeats < r.MaxSeats
                && r.Status == RideStatus.WaitingForPassengers
                && r.RidePassengers.All(rp => rp.UserId != userId) // Aseguramos que el usuario no esté ya en ese ride
                && r.DriverId != userId // Aseguramos que el usuario no sea el conductor
                && r.CreatedAt >= DateTime.UtcNow.AddMinutes(-10)) // Solo consideramos rides creados en los últimos 10 minutos
            .OrderBy(r => r.CreatedAt)
            .Take(5)
            .ToListAsync();

        Guid? joinedRideId = null;

        foreach (var candidate in candidateRides)
        {


            // Incremento atómico y cambio de estado condicional
            var rowsAffected = await _context.Rides
                .Where(r => r.Id == candidate.Id
                    && r.CurrentSeats < r.MaxSeats
                    && r.Status == RideStatus.WaitingForPassengers)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(r => r.CurrentSeats, r => r.CurrentSeats + 1)
                    .SetProperty(r => r.Status, r => r.CurrentSeats + 1 == r.MaxSeats ? RideStatus.SearchingDriver : r.Status)
                    .SetProperty(r => r.StatusChangedAt, DateTime.UtcNow));

            if (rowsAffected > 0)
            {
                var passenger = new RidePassenger
                {
                    UserId = userId,
                    RideId = candidate.Id,
                    Status = RidePassengerStatus.Joined,
                    JoinedAt = DateTime.UtcNow
                };

                try
                {
                    _context.RidePassengers.Add(passenger);
                    await _context.SaveChangesAsync();

                    joinedRideId = candidate.Id;
                    Console.WriteLine($"Usuario {userId} se unió exitosamente al ride existente {joinedRideId} usando ExecuteUpdateAsync.");

                    // --- Eventos SignalR ---
                    // Leemos el estado actual del ride directo de DB para los eventos
                    var rideSnapshot = await _context.Rides
                        .AsNoTracking()
                        .Where(r => r.Id == candidate.Id)
                        .Select(r => new
                        {
                            r.CurrentSeats,
                            r.MaxSeats,
                            r.Status,
                            r.OriginStopPointId,
                            StopPointName = r.OriginStopPoint.Name,
                            PassengerNames = r.RidePassengers.Select(rp => rp.User.FirstName).ToList()
                        })
                        .FirstOrDefaultAsync();

                    if (rideSnapshot != null)
                    {
                        var rideGroup = RideHub.GetRideGroupName(candidate.Id);

                        // Notificamos a todos en el grupo que hay un nuevo pasajero
                        await _hubContext.Clients.Group(rideGroup).SendAsync("PassengerJoined", new PassengerJoinedEvent
                        {
                            RideId = candidate.Id,
                            PassengerFirstName = rideSnapshot.PassengerNames.LastOrDefault() ?? string.Empty,
                            CurrentSeats = rideSnapshot.CurrentSeats,
                            MaxSeats = rideSnapshot.MaxSeats,
                            AllPassengerNames = rideSnapshot.PassengerNames
                        });

                        // Si el ride se llenó, notificamos que está listo y también a los conductores
                        if (rideSnapshot.Status == RideStatus.SearchingDriver)
                        {
                            await _hubContext.Clients.Group(rideGroup).SendAsync("RideReady", new RideReadyEvent
                            {
                                RideId = candidate.Id,
                                PassengerCount = rideSnapshot.CurrentSeats,
                                StopPointName = rideSnapshot.StopPointName
                            });

                            await _hubContext.Clients.Group("drivers").SendAsync("NewRideAvailable", new NewRideAvailableEvent
                            {
                                RideId = candidate.Id,
                                OriginStopPointId = rideSnapshot.OriginStopPointId,
                                OriginStopPointName = rideSnapshot.StopPointName,
                                PassengerCount = rideSnapshot.CurrentSeats,
                                CreatedAt = DateTime.UtcNow
                            });
                        }
                    }
                    // ----------------------
                    break;
                }
                catch (DbUpdateException ex)
                {
                    // Si falla por violación de restricción única u otra razón, desvinculamos la entidad
                    // para evitar inconsistencias en el ChangeTracker si intentamos crear otro ride más adelante
                    _context.Entry(passenger).State = EntityState.Detached;
                    Console.WriteLine($"Advertencia: Concurrencia detectada. No se pudo insertar el pasajero {userId} en el ride {candidate.Id}: {ex.Message}");
                }
            }
        }

        if (joinedRideId == null)
        {
            // Si no pudimos unirnos a ningún ride existente, creamos uno nuevo
            Console.WriteLine($"No se encontraron rides disponibles o falló la unión. Creando un nuevo ride para el usuario {userId}.");

            var newRide = new Ride
            {
                UniversityId = universityId,
                Direction = "ToUniversity", // HARDCODED
                OriginStopPointId = nearestStopPoint.StopPoint.Id,
                CurrentSeats = 1,
                MaxSeats = 3, // HARDCODED
                Status = RideStatus.WaitingForPassengers,
                CreatedAt = DateTime.UtcNow,
                StatusChangedAt = DateTime.UtcNow
            };

            _context.Rides.Add(newRide);
            await _context.SaveChangesAsync();

            var passenger = new RidePassenger
            {
                UserId = userId,
                RideId = newRide.Id,
                Status = RidePassengerStatus.Joined,
                JoinedAt = DateTime.UtcNow
            };

            _context.RidePassengers.Add(passenger);
            await _context.SaveChangesAsync();

            joinedRideId = newRide.Id;
            Console.WriteLine($"Nuevo ride creado con id {joinedRideId} para el usuario {userId}.");
        }

        // Recuperamos el estado final con una proyección optimizada, sin Includes innecesarios
        var response = await _context.Rides
            .AsNoTracking()
            .Where(r => r.Id == joinedRideId)
            .Select(r => new RideSearchResponse
            {
                RideId = r.Id,
                IsNewRide = r.CurrentSeats == 1,
                PassengerCount = r.CurrentSeats,
                MaxPassengers = r.MaxSeats,
                StopPointName = nearestStopPoint.StopPoint.Name,
                CreatedAt = r.CreatedAt,
                PassengerNames = r.RidePassengers.Select(rp => rp.User.FirstName).ToList()
            })
            .FirstOrDefaultAsync();

        if (response == null)
        {
            return Result<RideSearchResponse>.Fail("No se pudo recuperar la información del ride.");
        }

        return Result<RideSearchResponse>.Ok(response);
    }


    // Esta funcion será para los choferes, por el momento solo les listará los qe ya estan en estado SearchingDriver, pero en el futuro se puede ampliar para que vean rides en WaitingForPassengers que estén cerca de ellos y puedan elegir a cual unirse como conductor.
    public async Task<Result<List<RidesNearbyResponse>>> GetRidesNearbyAsync(RideSearchDto request, Guid userId)
    {
        var isDriver = await _context.Drivers.AnyAsync(d => d.UserId == userId);
        if (!isDriver)
            return Result<List<RidesNearbyResponse>>.Fail("No eres un chofer registrado mi king.");

        var stopPoints = await _context.StopPoints.ToListAsync();

        var nearestStopPoint = stopPoints
            .Select(sp => new
            {
                StopPoint = sp,
                Distance = CalculateDistanceMeters(request.Latitude, request.Longitude, sp.Latitude, sp.Longitude)
            })
            .Where(x => x.Distance <= (x.StopPoint.RadiusMeters + 500)) // Consideramos rides dentro del radio de la parada + 500 metros de tolerancia para los choferes
            .OrderBy(x => x.Distance)
            .ToList();

        var nearbyRides = await _context.Rides
            .AsNoTracking()
            .Where(r => r.Status == RideStatus.SearchingDriver
                && nearestStopPoint.Select(nsp => nsp.StopPoint.Id)
                    .Contains(r.OriginStopPointId))
            .ToListAsync();

        var result = nearbyRides.Select(r => new RidesNearbyResponse
        {
            RideId = r.Id,
            PassengerCount = r.CurrentSeats,
            OriginStopPointId = r.OriginStopPointId,
            DestinationStopPointId = r.DestinationStopPointId,
            OriginStopPointName = stopPoints.First(sp => sp.Id == r.OriginStopPointId).Name,
            DestinationStopPointName = r.DestinationStopPointId.HasValue
                ? stopPoints.First(sp => sp.Id == r.DestinationStopPointId.Value).Name
                : string.Empty,
            Direction = r.Direction,
            CreatedAt = r.CreatedAt
        }).ToList();
        return Result<List<RidesNearbyResponse>>.Ok(result);

    }

    // El famosisimo metodo de haversine para calcular distancia entre dos puntos geograficos.
    private static double CalculateDistanceMeters(double lat1, double lon1, double lat2, double lon2)
    {
        const double EarthRadiusMeters = 6371000; // Radio de la Tierra en metros

        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return EarthRadiusMeters * c;
    }
    private static double ToRadians(double angle)
    {
        return angle * (Math.PI / 180);
    }

    public async Task<Result<bool>> JoinRideAsDriverAsync(Guid rideId, Guid userId)
    {
        var ride = await _context.Rides.FirstOrDefaultAsync(r => r.Id == rideId);
        if (ride == null)
        {
            return Result<bool>.Fail("El ride no fue encontrado.");
        }
        if (ride.Status != RideStatus.SearchingDriver)
        {
            return Result<bool>.Fail("Este ride no está buscando conductor.");
        }
        var driver = await _context.Drivers
        .Include(d => d.Vehicles)
        .FirstOrDefaultAsync(d => d.UserId == userId);

        if (driver == null)
        {
            return Result<bool>.Fail("No eres un chofer registrado.");
        }
        var activeVehicle = driver.Vehicles.FirstOrDefault(d => d.IsActive);
        ride.DriverId = driver.Id;
        ride.VehicleId = activeVehicle?.Id; // Asignamos el primer vehículo activo del chofer
        ride.Status = RideStatus.DriverAssigned;
        ride.StatusChangedAt = DateTime.UtcNow;
        try
        {
            await _context.SaveChangesAsync();

            // --- Evento SignalR: notificar al grupo del ride que tiene conductor ---
            var driverUser = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.FirstName, u.LastName })
                .FirstOrDefaultAsync();

            await _hubContext.Clients.Group(RideHub.GetRideGroupName(rideId)).SendAsync("DriverAssigned", new DriverAssignedEvent
            {
                RideId = rideId,
                DriverFirstName = driverUser?.FirstName ?? string.Empty,
                DriverLastName = driverUser?.LastName ?? string.Empty,
                VehicleBrand = activeVehicle?.Brand,
                VehicleModel = activeVehicle?.Model,
                VehiclePlate = activeVehicle?.PlateNumber,
                VehicleColor = activeVehicle?.Color
            });
            // ---------------------------------------------------------------------

            return Result<bool>.Ok(true);
        }
        catch (DbUpdateException ex)
        {
            Console.WriteLine($"Error al asignar conductor al ride {rideId}: {ex.Message}");
            return Result<bool>.Fail("Ocurrió un error al intentar unirte como conductor. Por favor, intenta de nuevo.");
        }

    }

    public async Task<Result<bool>> CompleteAllRidesAsync()
    {
        var ridesToComplete = await _context.Rides.Where(r => r.Status != RideStatus.Completed).ToListAsync();

        foreach (var ride in ridesToComplete)
        {
            ride.Status = RideStatus.Completed;
            ride.StatusChangedAt = DateTime.UtcNow;
        }

        try
        {
            await _context.SaveChangesAsync();

            // --- Evento SignalR: broadcast a todos los clientes conectados ---
            await _hubContext.Clients.All.SendAsync("AllRidesReset", new AllRidesResetEvent
            {
                Message = "Todos los rides han sido marcados como completados (reset de pruebas).",
                ResetAt = DateTime.UtcNow
            });
            // -----------------------------------------------------------------

            return Result<bool>.Ok(true);
        }
        catch (DbUpdateException ex)
        {
            Console.WriteLine($"Error al completar los rides: {ex.Message}");
            return Result<bool>.Fail("Ocurrió un error al completar los rides. Por favor, intenta de nuevo.");
        }
    }
}