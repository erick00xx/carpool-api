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
    private readonly IRatingService _ratingService;

    public RideSearchService(ApplicationDbContext context, IHubContext<RideHub> hubContext, IRatingService ratingService)
    {
        _context = context;
        _hubContext = hubContext;
        _ratingService = ratingService;
    }
    public async Task<Result<RideSearchResponse>> SearchRidesAsync(RideSearchDto request, Guid userId, Guid universityId)
    {
        if (request.MaxSeats <= 1)
            return Result<RideSearchResponse>.Fail("El número máximo de asientos debe ser mayor a 1.");

        var destinationStopPoint = await _context.StopPoints
            .FirstOrDefaultAsync(sp => sp.Id == request.DestinationStopPointId && sp.IsActive && sp.IsDropoffPoint);

        if (destinationStopPoint == null)
            return Result<RideSearchResponse>.Fail("El paradero de destino no es válido, no está activo o no es un punto de llegada.");

        var stopPoints = await _context.StopPoints
            .Where(sp => sp.IsActive && sp.IsPickupPoint)
            .ToListAsync();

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
            return Result<RideSearchResponse>.Fail("No estás lo suficientemente cerca de una parada de recogida activa.");

        var routeFare = await _context.RouteFares
            .FirstOrDefaultAsync(rf => rf.OriginStopPointId == nearestStopPoint.StopPoint.Id 
                && rf.DestinationStopPointId == request.DestinationStopPointId);

        if (routeFare == null)
            return Result<RideSearchResponse>.Fail("No se ha configurado una tarifa para esta ruta de origen a destino.");

        var userHasActiveRide = await _context.RidePassengers
            .AnyAsync(rp => rp.UserId == userId 
                && (rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready || rp.Status == RidePassengerStatus.Boarded)
                && (rp.Ride.Status == RideStatus.WaitingForPassengers || rp.Ride.Status == RideStatus.SearchingDriver || rp.Ride.Status == RideStatus.DriverAssigned || rp.Ride.Status == RideStatus.InProgress));

        if (userHasActiveRide)
            return Result<RideSearchResponse>.Fail("Ya estás en un ride activo. No puedes unirte a otro ride hasta que el actual termine.");

        var candidateRides = await _context.Rides
            .AsNoTracking()
            .Where(r => r.OriginStopPointId == nearestStopPoint.StopPoint.Id
                && r.DestinationStopPointId == request.DestinationStopPointId // Coincide destino
                && r.MaxSeats == request.MaxSeats // Coincide capacidad
                && r.CurrentSeats < r.MaxSeats
                && (r.Status == RideStatus.WaitingForPassengers || r.Status == RideStatus.DriverAssigned)
                && r.RidePassengers.All(rp => rp.UserId != userId || (rp.Status != RidePassengerStatus.Joined && rp.Status != RidePassengerStatus.Ready && rp.Status != RidePassengerStatus.Boarded)) // Aseguramos que el usuario no esté activo en ese ride
                && r.DriverId != userId // Aseguramos que el usuario no sea el conductor
                && r.CreatedAt >= DateTime.UtcNow.AddMinutes(-10)) // Solo consideramos rides creados en los últimos 10 minutos
            .OrderBy(r => r.CreatedAt)
            .Take(5)
            .ToListAsync();

        Guid? joinedRideId = null;

        foreach (var candidate in candidateRides)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Incremento atómico y cambio de estado condicional
                var rowsAffected = await _context.Rides
                    .Where(r => r.Id == candidate.Id
                        && r.CurrentSeats < r.MaxSeats
                        && (r.Status == RideStatus.WaitingForPassengers || r.Status == RideStatus.DriverAssigned))
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(r => r.CurrentSeats, r => r.CurrentSeats + 1)
                        .SetProperty(r => r.Status, r => r.CurrentSeats + 1 == r.MaxSeats && r.DriverId == null ? RideStatus.SearchingDriver 
                        : r.CurrentSeats + 1 == r.MaxSeats && r.DriverId != null ? RideStatus.DriverAssigned : r.Status)
                        .SetProperty(r => r.StatusChangedAt, DateTime.UtcNow)
                        .SetProperty(r => r.UpdatedAt, DateTime.UtcNow)
                        );

                if (rowsAffected > 0)
                {
                    // Verificar si ya existía un registro de pasajero inactivo/cancelado para reactivarlo
                    var existingPassenger = await _context.RidePassengers
                        .FirstOrDefaultAsync(rp => rp.UserId == userId && rp.RideId == candidate.Id);

                    if (existingPassenger != null)
                    {
                        existingPassenger.Status = RidePassengerStatus.Joined;
                        existingPassenger.JoinedAt = DateTime.UtcNow;
                        _context.RidePassengers.Update(existingPassenger);
                    }
                    else
                    {
                        var passenger = new RidePassenger
                        {
                            UserId = userId,
                            RideId = candidate.Id,
                            Status = RidePassengerStatus.Joined,
                            JoinedAt = DateTime.UtcNow
                        };
                        _context.RidePassengers.Add(passenger);
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    joinedRideId = candidate.Id;
                    Console.WriteLine($"Usuario {userId} se unió exitosamente al ride existente {joinedRideId} usando ExecuteUpdateAsync.");

                    // --- Eventos SignalR ---
                    var rideSnapshot = await _context.Rides
                        .AsNoTracking()
                        .Where(r => r.Id == candidate.Id)
                        .Select(r => new
                        {
                            r.CurrentSeats,
                            r.MaxSeats,
                            r.Status,
                            r.OriginStopPointId,
                            r.TotalPrice,
                            StopPointName = r.OriginStopPoint.Name,
                            PassengerNames = r.RidePassengers
                                .Where(rp => rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready || rp.Status == RidePassengerStatus.Boarded)
                                .Select(rp => rp.User.FirstName).ToList()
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
                            AllPassengerNames = rideSnapshot.PassengerNames,
                            TotalPrice = rideSnapshot.TotalPrice,
                            PricePerPassenger = rideSnapshot.CurrentSeats > 0 ? rideSnapshot.TotalPrice / rideSnapshot.CurrentSeats : 0
                        });

                        // Si el ride se llenó, notificamos que está listo y también a los conductores
                        if (rideSnapshot.Status == RideStatus.SearchingDriver)
                        {
                            await _hubContext.Clients.Group(rideGroup).SendAsync("RideReady", new RideReadyEvent
                            {
                                RideId = candidate.Id,
                                PassengerCount = rideSnapshot.CurrentSeats,
                                StopPointName = rideSnapshot.StopPointName,
                                TotalPrice = rideSnapshot.TotalPrice,
                                PricePerPassenger = rideSnapshot.CurrentSeats > 0 ? rideSnapshot.TotalPrice / rideSnapshot.CurrentSeats : 0
                            });

                            await _hubContext.Clients.Group("drivers").SendAsync("NewRideAvailable", new NewRideAvailableEvent
                            {
                                RideId = candidate.Id,
                                OriginStopPointId = rideSnapshot.OriginStopPointId,
                                OriginStopPointName = rideSnapshot.StopPointName,
                                PassengerCount = rideSnapshot.CurrentSeats,
                                CreatedAt = DateTime.UtcNow,
                                TotalPrice = rideSnapshot.TotalPrice
                            });
                        }
                    }
                    break;
                }
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"Advertencia: Concurrencia o error detectado. No se pudo insertar el pasajero {userId} en el ride {candidate.Id}: {ex.Message}");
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
                DestinationStopPointId = request.DestinationStopPointId, // Guardar destino
                CurrentSeats = 1,
                MaxSeats = request.MaxSeats, // Guardar capacidad
                TotalPrice = routeFare.Price, // Guardar precio total
                Status = RideStatus.WaitingForPassengers,
                CreatedAt = DateTime.UtcNow,
                StatusChangedAt = DateTime.UtcNow
            };

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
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

                await transaction.CommitAsync();
                joinedRideId = newRide.Id;
                Console.WriteLine($"Nuevo ride creado con id {joinedRideId} para el usuario {userId}.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"Error al crear el nuevo viaje: {ex.Message}");
                return Result<RideSearchResponse>.Fail("No se pudo iniciar/crear el viaje debido a un problema de concurrencia o de base de datos.");
            }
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
                PassengerNames = r.RidePassengers
                    .Where(rp => rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready || rp.Status == RidePassengerStatus.Boarded)
                    .Select(rp => rp.User.FirstName).ToList(),
                TotalPrice = r.TotalPrice,
                PricePerPassenger = r.CurrentSeats > 0 ? r.TotalPrice / r.CurrentSeats : 0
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

        var delaySeconds = await _ratingService.GetDriverSearchDelaySecondsAsync(userId);
        var minAllowedStatusTime = DateTime.UtcNow.AddSeconds(-delaySeconds);

        var nearbyRides = await _context.Rides
            .AsNoTracking()
            .Where(r => r.Status == RideStatus.SearchingDriver
                && nearestStopPoint.Select(nsp => nsp.StopPoint.Id)
                    .Contains(r.OriginStopPointId)
                && (delaySeconds == 0 || r.StatusChangedAt <= minAllowedStatusTime))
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
        ride.UpdatedAt = DateTime.UtcNow;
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
                VehicleColor = activeVehicle?.Color,
                TotalPrice = ride.TotalPrice,
                PricePerPassenger = ride.CurrentSeats > 0 ? ride.TotalPrice / ride.CurrentSeats : 0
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

    public async Task<Result<bool>> LeaveRideAsync(Guid userId)
    {
        // 1. Verificar si es conductor en un ride activo (DriverAssigned)
        var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver != null)
        {
            var activeRideAsDriver = await _context.Rides
                .FirstOrDefaultAsync(r => r.DriverId == driver.Id && r.Status == RideStatus.DriverAssigned);

            if (activeRideAsDriver != null)
            {
                var rideId = activeRideAsDriver.Id;

                // Modificamos el ride atómicamente para devolverlo a SearchingDriver/WaitingForPassengers y limpiar los datos del conductor
                var rowsAffected = await _context.Rides
                    .Where(r => r.Id == rideId && r.Status == RideStatus.DriverAssigned)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(r => r.DriverId, (Guid?)null)
                        .SetProperty(r => r.VehicleId, (Guid?)null)
                        .SetProperty(r => r.DriverArrivedAt, (DateTime?)null)
                        .SetProperty(r => r.Status, r => r.CurrentSeats == r.MaxSeats ? RideStatus.SearchingDriver : RideStatus.WaitingForPassengers)
                        .SetProperty(r => r.StatusChangedAt, DateTime.UtcNow)
                        .SetProperty(r => r.UpdatedAt, DateTime.UtcNow));

                if (rowsAffected > 0)
                {
                    Console.WriteLine($"[LeaveRide] Conductor {userId} abandonó el ride {rideId} exitosamente.");

                    var rideSnapshot = await _context.Rides
                        .AsNoTracking()
                        .Where(r => r.Id == rideId)
                        .Select(r => new
                        {
                            r.CurrentSeats,
                            r.MaxSeats,
                            r.OriginStopPointId,
                            r.TotalPrice,
                            StopPointName = r.OriginStopPoint.Name
                        })
                        .FirstOrDefaultAsync();

                    var rideGroup = RideHub.GetRideGroupName(rideId);

                    await _hubContext.Clients.Group(rideGroup).SendAsync("DriverLeft", new DriverLeftEvent
                    {
                        RideId = rideId,
                        Message = "El conductor asignado ha cancelado/abandonado el viaje. Buscando un nuevo conductor...",
                        CurrentSeats = rideSnapshot?.CurrentSeats ?? 0,
                        MaxSeats = rideSnapshot?.MaxSeats ?? 0,
                        TotalPrice = rideSnapshot?.TotalPrice ?? 0,
                        PricePerPassenger = (rideSnapshot != null && rideSnapshot.CurrentSeats > 0) ? rideSnapshot.TotalPrice / rideSnapshot.CurrentSeats : 0
                    });

                    if (rideSnapshot != null)
                    {
                        await _hubContext.Clients.Group("drivers").SendAsync("NewRideAvailable", new NewRideAvailableEvent
                        {
                            RideId = rideId,
                            OriginStopPointId = rideSnapshot.OriginStopPointId,
                            OriginStopPointName = rideSnapshot.StopPointName,
                            PassengerCount = rideSnapshot.CurrentSeats,
                            CreatedAt = DateTime.UtcNow,
                            TotalPrice = rideSnapshot.TotalPrice
                        });
                    }

                    return Result<bool>.Ok(true);
                }
            }
        }

        // 2. Verificar si es pasajero en un ride activo
        var activePassenger = await _context.RidePassengers
            .Include(rp => rp.Ride)
            .FirstOrDefaultAsync(rp => rp.UserId == userId 
                && (rp.Ride.Status == RideStatus.WaitingForPassengers 
                    || rp.Ride.Status == RideStatus.SearchingDriver 
                    || rp.Ride.Status == RideStatus.DriverAssigned)
                && (rp.Status == RidePassengerStatus.Joined 
                    || rp.Status == RidePassengerStatus.Ready
                    || rp.Status == RidePassengerStatus.Boarded));

        if (activePassenger == null)
        {
            return Result<bool>.Fail("No estás en ningún ride activo del cual puedas salir.");
        }

        var targetRideId = activePassenger.RideId;
        var initialStatus = activePassenger.Ride.Status;

        var passengerUser = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.FirstName)
            .FirstOrDefaultAsync();

        // En lugar de eliminar, marcamos al pasajero como cancelado para conservar el historial
        activePassenger.Status = RidePassengerStatus.Cancelled;
        await _context.SaveChangesAsync();

        // Si otros pasajeros en el ride ya se habían marcado como 'Ready', al salir este pasajero
        // deben regresar al estado anterior 'Joined' y tener la oportunidad de continuar la búsqueda o marcar Ready nuevamente.
        var readyPassengers = await _context.RidePassengers
            .Where(rp => rp.RideId == targetRideId && rp.Status == RidePassengerStatus.Ready)
            .ToListAsync();

        if (readyPassengers.Count > 0)
        {
            foreach (var rp in readyPassengers)
            {
                rp.Status = RidePassengerStatus.Joined;
            }
            await _context.SaveChangesAsync();

            var rideGroup = RideHub.GetRideGroupName(targetRideId);
            await _hubContext.Clients.Group(rideGroup).SendAsync("RidePassengersUnreadied", new RidePassengersUnreadiedEvent
            {
                RideId = targetRideId,
                Reason = "Un pasajero abandonó el grupo. El estado de preparación ha sido reiniciado a búsqueda de pasajeros.",
                UnreadiedPassengerUserIds = readyPassengers.Select(rp => rp.UserId).ToList(),
                Timestamp = DateTime.UtcNow
            });
        }

        var updateRowsAffected = await _context.Rides
            .Where(r => r.Id == targetRideId && r.CurrentSeats > 0)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.CurrentSeats, r => r.CurrentSeats - 1)
                .SetProperty(r => r.MaxSeats, r => 
                    r.DriverId != null ? r.MaxSeats : 4 // Restaura capacidad a 4 si no hay chofer para permitir que más pasajeros se unan
                )
                .SetProperty(r => r.Status, r => 
                    r.CurrentSeats - 1 == 0 
                        ? RideStatus.Cancelled 
                        : (r.DriverId != null ? RideStatus.DriverAssigned : RideStatus.WaitingForPassengers)
                )
                .SetProperty(r => r.DriverId, r => r.CurrentSeats - 1 == 0 ? (Guid?)null : r.DriverId)
                .SetProperty(r => r.VehicleId, r => r.CurrentSeats - 1 == 0 ? (Guid?)null : r.VehicleId)
                .SetProperty(r => r.DriverArrivedAt, r => r.CurrentSeats - 1 == 0 ? (DateTime?)null : r.DriverArrivedAt)
                .SetProperty(r => r.StatusChangedAt, DateTime.UtcNow)
                .SetProperty(r => r.UpdatedAt, DateTime.UtcNow));

        if (updateRowsAffected > 0)
        {
            Console.WriteLine($"[LeaveRide] Pasajero {userId} abandonó el ride {targetRideId} exitosamente.");

            var updatedRideSnapshot = await _context.Rides
                        .AsNoTracking()
                        .Where(r => r.Id == targetRideId)
                        .Select(r => new
                        {
                            r.CurrentSeats,
                            r.MaxSeats,
                            r.Status,
                            r.OriginStopPointId,
                            r.DestinationStopPointId,
                            r.UniversityId,
                            r.DriverId,
                            r.TotalPrice,
                            PassengerNames = r.RidePassengers
                                .Where(rp => rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready || rp.Status == RidePassengerStatus.Boarded)
                                .Select(rp => rp.User.FirstName).ToList()
                        })
                        .FirstOrDefaultAsync();

            var rideGroup = RideHub.GetRideGroupName(targetRideId);

            if (updatedRideSnapshot != null)
            {
                if (updatedRideSnapshot.Status == RideStatus.Cancelled)
                {
                    await _hubContext.Clients.Group(rideGroup).SendAsync("RideCancelled", new RideCancelledEvent
                    {
                        RideId = targetRideId,
                        Reason = "El viaje fue cancelado porque no quedan pasajeros.",
                        CancelledAt = DateTime.UtcNow
                    });

                    if (initialStatus == RideStatus.SearchingDriver)
                    {
                        await _hubContext.Clients.Group("drivers").SendAsync("RideNoLongerAvailable", new RideNoLongerAvailableEvent
                        {
                            RideId = targetRideId,
                            Reason = "El ride fue cancelado."
                        });
                    }
                }
                else
                {
                    await _hubContext.Clients.Group(rideGroup).SendAsync("PassengerLeft", new PassengerLeftEvent
                    {
                        RideId = targetRideId,
                        PassengerUserId = userId,
                        PassengerFirstName = passengerUser ?? "Pasajero",
                        CurrentSeats = updatedRideSnapshot.CurrentSeats,
                        MaxSeats = updatedRideSnapshot.MaxSeats,
                        AllPassengerNames = updatedRideSnapshot.PassengerNames,
                        TotalPrice = updatedRideSnapshot.TotalPrice,
                        PricePerPassenger = updatedRideSnapshot.CurrentSeats > 0 ? updatedRideSnapshot.TotalPrice / updatedRideSnapshot.CurrentSeats : 0
                    });

                    if (initialStatus == RideStatus.SearchingDriver && updatedRideSnapshot.Status == RideStatus.WaitingForPassengers)
                    {
                        await _hubContext.Clients.Group("drivers").SendAsync("RideNoLongerAvailable", new RideNoLongerAvailableEvent
                        {
                            RideId = targetRideId,
                            Reason = "El ride volvió a fase de espera de pasajeros."
                        });
                    }

                    // --- REUBICACIÓN / FUSIÓN AUTOMÁTICA EN SEGUNDO PLANO ---
                    // Si el ride actual quedó sin chofer y en búsqueda, evaluamos si existe otro ride con la misma ruta
                    // cuyos pasajeros quepan COMPLETOS en los huecos disponibles (sin romper grupos ni dejar a nadie solo).
                    if (updatedRideSnapshot.DriverId == null && updatedRideSnapshot.Status == RideStatus.WaitingForPassengers && updatedRideSnapshot.CurrentSeats > 0)
                    {
                        int availableSlots = updatedRideSnapshot.MaxSeats - updatedRideSnapshot.CurrentSeats;
                        if (availableSlots > 0)
                        {
                            var candidateOtherRide = await _context.Rides
                                .Include(r => r.RidePassengers)
                                .Include(r => r.OriginStopPoint)
                                .Where(r => r.Id != targetRideId
                                    && r.OriginStopPointId == updatedRideSnapshot.OriginStopPointId
                                    && r.DestinationStopPointId == updatedRideSnapshot.DestinationStopPointId
                                    && r.UniversityId == updatedRideSnapshot.UniversityId
                                    && r.DriverId == null
                                    && (r.Status == RideStatus.WaitingForPassengers || r.Status == RideStatus.SearchingDriver)
                                    && r.CurrentSeats > 0
                                    && r.CurrentSeats <= availableSlots)
                                .OrderByDescending(r => r.CurrentSeats)
                                .ThenBy(r => r.CreatedAt)
                                .FirstOrDefaultAsync();

                            if (candidateOtherRide != null)
                            {
                                var passengersToMove = candidateOtherRide.RidePassengers
                                    .Where(rp => rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready)
                                    .ToList();

                                if (passengersToMove.Count > 0)
                                {
                                    foreach (var p in passengersToMove)
                                    {
                                        p.RideId = targetRideId;
                                        p.Status = RidePassengerStatus.Joined; // Reiniciar a Joined en el nuevo grupo
                                    }

                                    int movedCount = passengersToMove.Count;
                                    var currentTargetRide = await _context.Rides.Include(r => r.OriginStopPoint).FirstOrDefaultAsync(r => r.Id == targetRideId);
                                    if (currentTargetRide != null)
                                    {
                                        currentTargetRide.CurrentSeats += movedCount;
                                        candidateOtherRide.CurrentSeats = 0;
                                        candidateOtherRide.Status = RideStatus.Cancelled;
                                        await _context.SaveChangesAsync();

                                        var oldRideGroup = RideHub.GetRideGroupName(candidateOtherRide.Id);
                                        await _hubContext.Clients.Group(oldRideGroup).SendAsync("RideMerged", new RideMergedEvent
                                        {
                                            SourceRideId = candidateOtherRide.Id,
                                            TargetRideId = targetRideId,
                                            Message = "Tu grupo ha sido fusionado automáticamente con otro viaje disponible en tu mismo paradero.",
                                            NewCurrentSeats = currentTargetRide.CurrentSeats,
                                            MaxSeats = currentTargetRide.MaxSeats,
                                            MergedAt = DateTime.UtcNow
                                        });

                                        await _hubContext.Clients.Group(rideGroup).SendAsync("PassengersMerged", new
                                        {
                                            RideId = targetRideId,
                                            NewCurrentSeats = currentTargetRide.CurrentSeats,
                                            MaxSeats = currentTargetRide.MaxSeats,
                                            Message = $"Se unieron {movedCount} pasajeros de otro viaje compatible."
                                        });

                                        // Si al fusionarse se llenó el ride:
                                        if (currentTargetRide.CurrentSeats >= currentTargetRide.MaxSeats && currentTargetRide.DriverId == null)
                                        {
                                            currentTargetRide.Status = RideStatus.SearchingDriver;
                                            currentTargetRide.StatusChangedAt = DateTime.UtcNow;
                                            await _context.SaveChangesAsync();

                                            await _hubContext.Clients.Group(rideGroup).SendAsync("RideReady", new RideReadyEvent
                                            {
                                                RideId = currentTargetRide.Id,
                                                PassengerCount = currentTargetRide.CurrentSeats,
                                                StopPointName = currentTargetRide.OriginStopPoint?.Name ?? string.Empty,
                                                TotalPrice = currentTargetRide.TotalPrice,
                                                PricePerPassenger = currentTargetRide.CurrentSeats > 0 ? currentTargetRide.TotalPrice / currentTargetRide.CurrentSeats : 0
                                            });

                                            await _hubContext.Clients.Group("drivers").SendAsync("NewRideAvailable", new NewRideAvailableEvent
                                            {
                                                RideId = currentTargetRide.Id,
                                                OriginStopPointId = currentTargetRide.OriginStopPointId,
                                                OriginStopPointName = currentTargetRide.OriginStopPoint?.Name ?? string.Empty,
                                                PassengerCount = currentTargetRide.CurrentSeats,
                                                CreatedAt = DateTime.UtcNow,
                                                TotalPrice = currentTargetRide.TotalPrice
                                            });
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return Result<bool>.Ok(true);
        }

        return Result<bool>.Fail("Ocurrió un error al intentar actualizar el estado del viaje.");
    }

    public async Task<Result<bool>> DriverArrivedAsync(Guid userId)
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null)
            return Result<bool>.Fail("No eres un conductor registrado.");

        var ride = await _context.Rides
            .FirstOrDefaultAsync(r => r.DriverId == driver.Id && r.Status == RideStatus.DriverAssigned);

        if (ride == null)
            return Result<bool>.Fail("No tienes ningún viaje activo asignado en espera.");

        ride.DriverArrivedAt = DateTime.UtcNow;
        ride.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var rideGroup = RideHub.GetRideGroupName(ride.Id);
        await _hubContext.Clients.Group(rideGroup).SendAsync("DriverArrived", new DriverArrivedEvent
        {
            RideId = ride.Id,
            Message = "El conductor ha llegado al paradero.",
            ArrivedAt = DateTime.UtcNow
        });

        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> ConfirmPassengerBoardingAsync(Guid userId)
    {
        var passenger = await _context.RidePassengers
            .Include(rp => rp.Ride)
            .FirstOrDefaultAsync(rp => rp.UserId == userId 
                && (rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready)
                && rp.Ride.Status == RideStatus.DriverAssigned);

        if (passenger == null)
            return Result<bool>.Fail("No estás en ningún viaje asignado para confirmar abordaje.");

        if (passenger.Ride.DriverArrivedAt == null)
            return Result<bool>.Fail("No puedes confirmar abordaje hasta que el conductor haya llegado al paradero.");

        passenger.Status = RidePassengerStatus.Boarded;
        await _context.SaveChangesAsync();

        var rideSnapshot = await _context.Rides
            .AsNoTracking()
            .Where(r => r.Id == passenger.RideId)
            .Select(r => new
            {
                r.CurrentSeats,
                r.MaxSeats,
                r.Status,
                r.TotalPrice,
                ConfirmedUserIds = r.RidePassengers
                    .Where(rp => rp.Status == RidePassengerStatus.Boarded)
                    .Select(rp => rp.UserId)
                    .ToList(),
                PassengerNames = r.RidePassengers
                    .Where(rp => rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready || rp.Status == RidePassengerStatus.Boarded)
                    .Select(rp => rp.User.FirstName)
                    .ToList()
            })
            .FirstOrDefaultAsync();

        var rideGroup = RideHub.GetRideGroupName(passenger.RideId);

        var passengerName = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.FirstName)
            .FirstOrDefaultAsync();

        if (rideSnapshot != null)
        {
            await _hubContext.Clients.Group(rideGroup).SendAsync("PassengerConfirmedBoarding", new PassengerConfirmedBoardingEvent
            {
                RideId = passenger.RideId,
                PassengerUserId = userId,
                PassengerFirstName = passengerName ?? "Pasajero",
                Message = $"{passengerName} ha confirmado que está a bordo.",
                ConfirmedPassengerUserIds = rideSnapshot.ConfirmedUserIds
            });

            if (rideSnapshot.CurrentSeats == rideSnapshot.ConfirmedUserIds.Count && rideSnapshot.CurrentSeats == rideSnapshot.MaxSeats)
            {
                var rowsAffected = await _context.Rides
                    .Where(r => r.Id == passenger.RideId && r.Status == RideStatus.DriverAssigned)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(r => r.Status, RideStatus.InProgress)
                        .SetProperty(r => r.StatusChangedAt, DateTime.UtcNow)
                        .SetProperty(r => r.UpdatedAt, DateTime.UtcNow));

                if (rowsAffected > 0)
                {
                    await _hubContext.Clients.Group(rideGroup).SendAsync("RideStarted", new RideStartedEvent
                    {
                        RideId = passenger.RideId,
                        Message = "El viaje ha iniciado automáticamente porque el vehículo está lleno y todos confirmaron.",
                        StartedAt = DateTime.UtcNow,
                        TotalPrice = rideSnapshot.TotalPrice,
                        PricePerPassenger = rideSnapshot.CurrentSeats > 0 ? rideSnapshot.TotalPrice / rideSnapshot.CurrentSeats : 0
                    });
                }
            }
        }

        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> StartTripAsync(Guid userId)
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null)
            return Result<bool>.Fail("No eres un conductor registrado.");

        var ride = await _context.Rides
            .Include(r => r.RidePassengers)
            .FirstOrDefaultAsync(r => r.DriverId == driver.Id 
                && (r.Status == RideStatus.DriverAssigned || r.Status == RideStatus.WaitingForPassengers));

        if (ride == null)
            return Result<bool>.Fail("No tienes ningún viaje activo asignado en espera para iniciar.");

        // Obtenemos los pasajeros que sí confirmaron y los que quedaron colgados (joined pero no boarded)
        var boardedPassengers = ride.RidePassengers
            .Where(rp => rp.Status == RidePassengerStatus.Boarded)
            .ToList();

        var nonBoardedPassengers = ride.RidePassengers
            .Where(rp => rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready)
            .ToList();

        if (!boardedPassengers.Any() && !nonBoardedPassengers.Any())
            return Result<bool>.Fail("No puedes iniciar un viaje sin pasajeros.");

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // Si hay pasajeros que se unieron pero no confirmaron abordaje (celular sin batería, tardanza, etc.),
            // los marcamos automáticamente como cancelados para liberar sus estados y actualizar el ride.
            if (nonBoardedPassengers.Any())
            {
                foreach (var passenger in nonBoardedPassengers)
                {
                    passenger.Status = RidePassengerStatus.Cancelled;
                }
            }

            // Los asientos actuales serán exactamente los pasajeros que sí abordaron
            ride.CurrentSeats = boardedPassengers.Count;

            if (ride.CurrentSeats == 0)
            {
                ride.Status = RideStatus.Cancelled;
                ride.StatusChangedAt = DateTime.UtcNow;
                ride.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                var rideGroup = RideHub.GetRideGroupName(ride.Id);
                await _hubContext.Clients.Group(rideGroup).SendAsync("RideCancelled", new RideCancelledEvent
                {
                    RideId = ride.Id,
                    Reason = "El viaje fue cancelado porque ningún pasajero abordó.",
                    CancelledAt = DateTime.UtcNow
                });

                return Result<bool>.Fail("El viaje se canceló automáticamente porque ningún pasajero abordó.");
            }

            ride.Status = RideStatus.InProgress;
            ride.StatusChangedAt = DateTime.UtcNow;
            ride.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var rideGroupForStart = RideHub.GetRideGroupName(ride.Id);
            await _hubContext.Clients.Group(rideGroupForStart).SendAsync("RideStarted", new RideStartedEvent
            {
                RideId = ride.Id,
                Message = "El conductor ha iniciado el viaje.",
                StartedAt = DateTime.UtcNow,
                TotalPrice = ride.TotalPrice,
                PricePerPassenger = ride.CurrentSeats > 0 ? ride.TotalPrice / ride.CurrentSeats : 0
            });

            await _hubContext.Clients.Group("drivers").SendAsync("RideNoLongerAvailable", new RideNoLongerAvailableEvent
            {
                RideId = ride.Id,
                Reason = "El viaje ha iniciado."
            });

            return Result<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            Console.WriteLine($"Error al iniciar el viaje {ride.Id}: {ex.Message}");
            return Result<bool>.Fail("Ocurrió un error al intentar iniciar el viaje. Por favor, intenta de nuevo.");
        }
    }

    public async Task<Result<bool>> CompleteTripAsync(Guid userId)
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null)
            return Result<bool>.Fail("No eres un conductor registrado.");

        var ride = await _context.Rides
            .Include(r => r.RidePassengers)
            .FirstOrDefaultAsync(r => r.DriverId == driver.Id && r.Status == RideStatus.InProgress);

        if (ride == null)
            return Result<bool>.Fail("No tienes ningún viaje activo en progreso para completar.");

        foreach (var rp in ride.RidePassengers)
        {
            if (rp.Status == RidePassengerStatus.Boarded || rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready)
            {
                rp.Status = RidePassengerStatus.DroppedOff;
            }
        }

        ride.Status = RideStatus.Completed;
        ride.StatusChangedAt = DateTime.UtcNow;
        ride.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var rideGroup = RideHub.GetRideGroupName(ride.Id);
        await _hubContext.Clients.Group(rideGroup).SendAsync("RideCompleted", new RideCompletedEvent
        {
            RideId = ride.Id,
            Message = "Hemos llegado al destino. ¡Gracias por viajar con nosotros!",
            CompletedAt = DateTime.UtcNow,
            TotalPrice = ride.TotalPrice,
            PricePerPassenger = ride.CurrentSeats > 0 ? ride.TotalPrice / ride.CurrentSeats : 0
        });

        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> CloseRideAndSearchDriverAsync(Guid userId)
    {
        var passenger = await _context.RidePassengers
            .Include(rp => rp.Ride)
            .ThenInclude(r => r.OriginStopPoint)
            .FirstOrDefaultAsync(rp => rp.UserId == userId 
                && (rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready)
                && rp.Ride.Status == RideStatus.WaitingForPassengers);

        if (passenger == null)
            return Result<bool>.Fail("No estás en ningún viaje activo en espera de pasajeros que puedas cerrar.");

        var ride = passenger.Ride;

        // Fija MaxSeats al número actual de pasajeros y cambia el estado a SearchingDriver (o DriverAssigned si el chofer ya existiera)
        var rowsAffected = await _context.Rides
            .Where(r => r.Id == ride.Id && r.Status == RideStatus.WaitingForPassengers)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.MaxSeats, r => r.CurrentSeats)
                .SetProperty(r => r.Status, r => r.DriverId != null ? RideStatus.DriverAssigned : RideStatus.SearchingDriver)
                .SetProperty(r => r.StatusChangedAt, DateTime.UtcNow)
                .SetProperty(r => r.UpdatedAt, DateTime.UtcNow));

        if (rowsAffected > 0)
        {
            var rideGroup = RideHub.GetRideGroupName(ride.Id);
            await _hubContext.Clients.Group(rideGroup).SendAsync("RideReady", new RideReadyEvent
            {
                RideId = ride.Id,
                PassengerCount = ride.CurrentSeats,
                StopPointName = ride.OriginStopPoint?.Name ?? string.Empty
            });

            if (ride.DriverId == null)
            {
                await _hubContext.Clients.Group("drivers").SendAsync("NewRideAvailable", new NewRideAvailableEvent
                {
                    RideId = ride.Id,
                    OriginStopPointId = ride.OriginStopPointId,
                    OriginStopPointName = ride.OriginStopPoint?.Name ?? string.Empty,
                    PassengerCount = ride.CurrentSeats,
                    CreatedAt = DateTime.UtcNow
                });
            }

            return Result<bool>.Ok(true);
        }

        return Result<bool>.Fail("No se pudo actualizar el estado del viaje.");
    }

    public async Task<Result<bool>> ConfirmPassengerBoardingByDriverAsync(Guid passengerUserId, Guid driverUserId)
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.UserId == driverUserId);
        if (driver == null)
            return Result<bool>.Fail("No eres un conductor registrado.");

        var passenger = await _context.RidePassengers
            .Include(rp => rp.Ride)
            .FirstOrDefaultAsync(rp => rp.UserId == passengerUserId 
                && (rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready)
                && rp.Ride.DriverId == driver.Id
                && rp.Ride.Status == RideStatus.DriverAssigned);

        if (passenger == null)
            return Result<bool>.Fail("El pasajero especificado no está en tu viaje en estado para confirmar abordaje.");

        // Marcamos al pasajero como a bordo
        passenger.Status = RidePassengerStatus.Boarded;
        await _context.SaveChangesAsync();

        var rideSnapshot = await _context.Rides
            .AsNoTracking()
            .Where(r => r.Id == passenger.RideId)
            .Select(r => new
            {
                r.CurrentSeats,
                r.MaxSeats,
                r.Status,
                ConfirmedUserIds = r.RidePassengers
                    .Where(rp => rp.Status == RidePassengerStatus.Boarded)
                    .Select(rp => rp.UserId)
                    .ToList()
            })
            .FirstOrDefaultAsync();

        var rideGroup = RideHub.GetRideGroupName(passenger.RideId);

        var passengerName = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == passengerUserId)
            .Select(u => u.FirstName)
            .FirstOrDefaultAsync();

        if (rideSnapshot != null)
        {
            await _hubContext.Clients.Group(rideGroup).SendAsync("PassengerConfirmedBoarding", new PassengerConfirmedBoardingEvent
            {
                RideId = passenger.RideId,
                PassengerUserId = passengerUserId,
                PassengerFirstName = passengerName ?? "Pasajero",
                Message = $"El conductor ha verificado a {passengerName} a bordo.",
                ConfirmedPassengerUserIds = rideSnapshot.ConfirmedUserIds
            });

            if (rideSnapshot.CurrentSeats == rideSnapshot.ConfirmedUserIds.Count && rideSnapshot.CurrentSeats == rideSnapshot.MaxSeats)
            {
                var rowsAffected = await _context.Rides
                    .Where(r => r.Id == passenger.RideId && r.Status == RideStatus.DriverAssigned)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(r => r.Status, RideStatus.InProgress)
                        .SetProperty(r => r.StatusChangedAt, DateTime.UtcNow)
                        .SetProperty(r => r.UpdatedAt, DateTime.UtcNow));

                if (rowsAffected > 0)
                {
                    await _hubContext.Clients.Group(rideGroup).SendAsync("RideStarted", new RideStartedEvent
                    {
                        RideId = passenger.RideId,
                        Message = "El viaje ha iniciado automáticamente porque el vehículo está lleno y todos confirmaron.",
                        StartedAt = DateTime.UtcNow
                    });
                }
            }
        }

        return Result<bool>.Ok(true);
    }

    public async Task<Result<PassengerReadyResponseDto>> SetPassengerReadyAsync(Guid userId)
    {
        var passenger = await _context.RidePassengers
            .Include(rp => rp.Ride)
                .ThenInclude(r => r.OriginStopPoint)
            .Include(rp => rp.User)
            .FirstOrDefaultAsync(rp => rp.UserId == userId 
                && (rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready)
                && rp.Ride.Status == RideStatus.WaitingForPassengers);

        if (passenger == null)
            return Result<PassengerReadyResponseDto>.Fail("No estás en ningún viaje en espera de pasajeros que puedas marcar como listo.");

        var ride = passenger.Ride;
        passenger.Status = RidePassengerStatus.Ready;
        await _context.SaveChangesAsync();

        var activePassengers = await _context.RidePassengers
            .Include(rp => rp.User)
            .Where(rp => rp.RideId == ride.Id 
                && (rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready))
            .ToListAsync();

        int totalActive = activePassengers.Count;
        int readyCount = activePassengers.Count(p => p.Status == RidePassengerStatus.Ready);
        bool allReady = totalActive > 0 && readyCount == totalActive;

        var rideGroup = RideHub.GetRideGroupName(ride.Id);

        // Notificar a todos en el grupo que un pasajero se marcó como listo
        await _hubContext.Clients.Group(rideGroup).SendAsync("PassengerReadyStatusUpdated", new PassengerReadyStatusEvent
        {
            RideId = ride.Id,
            PassengerUserId = userId,
            PassengerFirstName = passenger.User?.FirstName ?? "Pasajero",
            Status = RidePassengerStatus.Ready,
            ReadyCount = readyCount,
            TotalPassengers = totalActive,
            AllPassengersReady = allReady,
            Timestamp = DateTime.UtcNow
        });

        // Si todos los pasajeros del grupo se pusieron listos, se cierra automáticamente y busca chofer
        if (allReady)
        {
            await CloseRideAndSearchDriverAsync(userId);
        }

        return Result<PassengerReadyResponseDto>.Ok(new PassengerReadyResponseDto
        {
            RideId = ride.Id,
            PassengerUserId = userId,
            Status = RidePassengerStatus.Ready,
            ReadyCount = readyCount,
            TotalPassengers = totalActive,
            AllPassengersReady = allReady,
            Message = allReady 
                ? "¡Todos los pasajeros están listos! Se ha iniciado la búsqueda de conductor automáticamente." 
                : $"Te has marcado como listo ({readyCount}/{totalActive}). Esperando a los demás compañeros."
        });
    }

    public async Task<Result<PassengerReadyResponseDto>> SetPassengerUnreadyAsync(Guid userId)
    {
        var passenger = await _context.RidePassengers
            .Include(rp => rp.Ride)
            .Include(rp => rp.User)
            .FirstOrDefaultAsync(rp => rp.UserId == userId 
                && rp.Status == RidePassengerStatus.Ready
                && rp.Ride.Status == RideStatus.WaitingForPassengers);

        if (passenger == null)
            return Result<PassengerReadyResponseDto>.Fail("No estás en estado de preparado en ningún viaje en espera.");

        var ride = passenger.Ride;
        passenger.Status = RidePassengerStatus.Joined;
        await _context.SaveChangesAsync();

        var activePassengers = await _context.RidePassengers
            .Where(rp => rp.RideId == ride.Id 
                && (rp.Status == RidePassengerStatus.Joined || rp.Status == RidePassengerStatus.Ready))
            .ToListAsync();

        int totalActive = activePassengers.Count;
        int readyCount = activePassengers.Count(p => p.Status == RidePassengerStatus.Ready);

        var rideGroup = RideHub.GetRideGroupName(ride.Id);
        await _hubContext.Clients.Group(rideGroup).SendAsync("PassengerReadyStatusUpdated", new PassengerReadyStatusEvent
        {
            RideId = ride.Id,
            PassengerUserId = userId,
            PassengerFirstName = passenger.User?.FirstName ?? "Pasajero",
            Status = RidePassengerStatus.Joined,
            ReadyCount = readyCount,
            TotalPassengers = totalActive,
            AllPassengersReady = false,
            Timestamp = DateTime.UtcNow
        });

        return Result<PassengerReadyResponseDto>.Ok(new PassengerReadyResponseDto
        {
            RideId = ride.Id,
            PassengerUserId = userId,
            Status = RidePassengerStatus.Joined,
            ReadyCount = readyCount,
            TotalPassengers = totalActive,
            AllPassengersReady = false,
            Message = "Has cancelado tu estado de preparado."
        });
    }

    public async Task<Result<RideLocationDto>> UpdateRideLocationAsync(Guid driverUserId, Guid? rideId, UpdateRideLocationDto dto)
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.UserId == driverUserId && d.IsActive);
        if (driver == null)
            return Result<RideLocationDto>.Fail("No eres un conductor registrado.");

        var query = _context.Rides.Where(r => r.DriverId == driver.Id
            && (r.Status == RideStatus.DriverAssigned || r.Status == RideStatus.InProgress));

        if (rideId.HasValue && rideId.Value != Guid.Empty)
        {
            query = query.Where(r => r.Id == rideId.Value);
        }

        var ride = await query.FirstOrDefaultAsync();
        if (ride == null)
            return Result<RideLocationDto>.Fail("No tienes ningún viaje activo en curso o asignado.");

        ride.CurrentLatitude = dto.Latitude;
        ride.CurrentLongitude = dto.Longitude;
        ride.LastLocationUpdate = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var locationEvent = new RideLocationUpdatedEvent
        {
            RideId = ride.Id,
            DriverId = driver.Id,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            Heading = dto.Heading,
            Speed = dto.Speed,
            UpdatedAt = ride.LastLocationUpdate.Value
        };

        var rideGroup = RideHub.GetRideGroupName(ride.Id);
        await _hubContext.Clients.Group(rideGroup).SendAsync("RideLocationUpdated", locationEvent);

        return Result<RideLocationDto>.Ok(new RideLocationDto
        {
            RideId = ride.Id,
            DriverId = driver.Id,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            LastLocationUpdate = ride.LastLocationUpdate,
            Status = ride.Status.ToString()
        });
    }

    public async Task<Result<RideLocationDto>> GetRideLocationAsync(Guid rideId)
    {
        var ride = await _context.Rides
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == rideId);

        if (ride == null)
            return Result<RideLocationDto>.Fail("Viaje no encontrado.");

        return Result<RideLocationDto>.Ok(new RideLocationDto
        {
            RideId = ride.Id,
            DriverId = ride.DriverId,
            Latitude = ride.CurrentLatitude,
            Longitude = ride.CurrentLongitude,
            LastLocationUpdate = ride.LastLocationUpdate,
            Status = ride.Status.ToString()
        });
    }
}