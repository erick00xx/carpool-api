using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Models;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class RideSearchService : IRideSearchService
{
    private readonly ApplicationDbContext _context;
    public RideSearchService(ApplicationDbContext context)
    {
        _context = context;
    }
    public async Task<Result<RideSearchResponse>> SearchRidesAsync(RideSearchRequest request, Guid userId, Guid universityId)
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

        var userHasActiveRide = await _context.Rides
            .Include(r => r.RidePassengers)
            .AnyAsync(r => r.RidePassengers.Any(rp => rp.UserId == userId) && (r.Status == RideStatus.WaitingForPassengers || r.Status == RideStatus.SearchingDriver || r.Status == RideStatus.DriverAssigned || r.Status == RideStatus.InProgress));
        
        if (userHasActiveRide)
            return Result<RideSearchResponse>.Fail("Ya estás en un ride activo. No puedes unirte a otro ride hasta que el actual termine.");

        var ride = await _context.Rides
            .Include(r => r.RidePassengers)
            .Where(r => r.OriginStopPointId == nearestStopPoint.StopPoint.Id
                && r.CurrentSeats < r.MaxSeats
                && r.Status == RideStatus.WaitingForPassengers
                && r.RidePassengers.All(rp => rp.UserId != userId) // Aseguramos que el usuario no esté ya en ese ride
                && r.DriverId != userId // Aseguramos que el usuario no sea el conductor
                && r.CreatedAt >= DateTime.UtcNow.AddMinutes(-10)) // Solo consideramos rides creados en los últimos 30 minutos
            .OrderBy(r => r.CreatedAt)
            .FirstOrDefaultAsync();

        if (ride != null)
        {

            ride.CurrentSeats += 1;
            ride.Status = ride.CurrentSeats == ride.MaxSeats ? RideStatus.SearchingDriver : RideStatus.WaitingForPassengers;
            ride.RidePassengers.Add(new RidePassenger
            {
                UserId = userId,
                RideId = ride.Id
            });


            var rowsAffected = await _context.Rides
                .Where(r => r.Id == ride.Id && r.CurrentSeats < r.MaxSeats) // Aseguramos que el ride aún tenga espacio para otro pasajero
                .ExecuteUpdateAsync(setters => 
                    setters.SetProperty(r => r.CurrentSeats, r => r.CurrentSeats + 1));
            
            
            if (rowsAffected == 0)
            {
                ride = null;
            }

            Console.WriteLine($"Usuario {userId} agregado exitosamente al ride {ride.Id}. Ahora tiene {ride.CurrentSeats} pasajeros.");

            Console.WriteLine($"Fin del If");
        }
        if (ride == null)
        {
            // Si no encontramos un ride, creamos uno nuevo con el usuario como primer pasajero
            Console.WriteLine($"Creando un nuevo ride para el usuario {userId} en el stop point {nearestStopPoint.StopPoint.Name}.");
            ride = new Ride
            {
                UniversityId = universityId,
                Direction = "ToUniversity", // HARCODEADO
                OriginStopPointId = nearestStopPoint.StopPoint.Id,
                CurrentSeats = 1,
                MaxSeats = 4, // HARCODEADO -> Luego vendrá en la peticion, por ahora lo dejo hardcodeado
                Status = RideStatus.WaitingForPassengers,
                CreatedAt = DateTime.UtcNow
            };
            _context.Rides.Add(ride);
            await _context.SaveChangesAsync();
            Console.WriteLine($"Nuevo ride creado con id {ride.Id} para el usuario {userId}.");

            try
            {
                Console.WriteLine($"Intentando agregar al usuario {userId} como pasajero del nuevo ride {ride.Id}.");
                _context.RidePassengers.Add(new RidePassenger
                {
                    UserId = userId,
                    RideId = ride.Id
                });
                await _context.SaveChangesAsync();
                Console.WriteLine($"Usuario {userId} agregado exitosamente al ride {ride.Id}.");
            }
            catch (Exception ex)
            {
                // Si hay un error al agregar el pasajero, eliminamos el ride creado para evitar inconsistencias
                _context.Rides.Remove(ride);
                await _context.SaveChangesAsync();
                return Result<RideSearchResponse>.Fail("Error al crear un ride y unirse como pasajero: " + ex.Message);
            }
            
            Console.WriteLine($"Fin del Else");
        }


        return Result<RideSearchResponse>.Ok(new RideSearchResponse
        {
            RideId = ride.Id,
            IsNewRide = ride.CurrentSeats == 1, // Si solo tiene 1 pasajero, es porque se acaba de crear
            PassengerCount = ride.CurrentSeats,
            MaxPassengers = ride.MaxSeats,
            StopPointName = nearestStopPoint.StopPoint.Name,
            CreatedAt = ride.CreatedAt,
            PassengerNames = await _context.Users
                .Where(u => ride.RidePassengers.Select(rp => rp.UserId).Contains(u.Id))
                .Select(u => u.FirstName)
                .ToListAsync()
        });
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


}