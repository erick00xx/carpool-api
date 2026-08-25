using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Models;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class RatingService : IRatingService
{
    private readonly ApplicationDbContext _context;

    public RatingService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<bool>> SubmitDriverRatingAsync(Guid evaluatorUserId, CreateDriverRatingDto dto)
    {
        var ride = await _context.Rides
            .Include(r => r.Driver)
            .FirstOrDefaultAsync(r => r.Id == dto.RideId);

        if (ride == null)
            return Result<bool>.Fail("Viaje no encontrado.");

        if (ride.Status != RideStatus.Completed)
            return Result<bool>.Fail("Solo se pueden calificar viajes que estén en estado completado.");

        if (ride.Driver == null)
            return Result<bool>.Fail("El viaje no tiene un conductor asignado.");

        var targetUserId = ride.Driver.UserId;

        if (evaluatorUserId == targetUserId)
            return Result<bool>.Fail("No puedes calificarte a ti mismo.");

        var isPassenger = await _context.RidePassengers
            .AnyAsync(rp => rp.RideId == dto.RideId && rp.UserId == evaluatorUserId);

        if (!isPassenger)
            return Result<bool>.Fail("No puedes calificar al conductor de un viaje en el que no participaste como pasajero.");

        var existingRating = await _context.RideRatings
            .AnyAsync(rr => rr.RideId == dto.RideId && rr.EvaluatorUserId == evaluatorUserId && rr.TargetUserId == targetUserId);

        if (existingRating)
            return Result<bool>.Fail("Ya has calificado al conductor para este viaje.");

        var score = Enum.IsDefined(typeof(RideRatingScore), dto.Score) ? dto.Score : RideRatingScore.Neutral;

        var rating = new RideRating
        {
            RideId = dto.RideId,
            EvaluatorUserId = evaluatorUserId,
            TargetUserId = targetUserId,
            Score = score,
            Comment = dto.Comment?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.RideRatings.Add(rating);
        await _context.SaveChangesAsync();

        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> SubmitPassengerRatingsAsync(Guid evaluatorUserId, CreateBatchPassengerRatingsDto dto)
    {
        var ride = await _context.Rides
            .Include(r => r.Driver)
            .FirstOrDefaultAsync(r => r.Id == dto.RideId);

        if (ride == null)
            return Result<bool>.Fail("Viaje no encontrado.");

        if (ride.Status != RideStatus.Completed)
            return Result<bool>.Fail("Solo se pueden calificar viajes que estén en estado completado.");

        if (ride.Driver == null || ride.Driver.UserId != evaluatorUserId)
            return Result<bool>.Fail("Solo el conductor del viaje puede calificar a los pasajeros.");

        if (dto.Ratings == null || dto.Ratings.Count == 0)
            return Result<bool>.Fail("Debes proporcionar al menos una calificación de pasajero.");

        var ridePassengerUserIds = await _context.RidePassengers
            .Where(rp => rp.RideId == dto.RideId)
            .Select(rp => rp.UserId)
            .ToListAsync();

        var newRatings = new List<RideRating>();

        foreach (var item in dto.Ratings)
        {
            if (!ridePassengerUserIds.Contains(item.TargetUserId))
                continue; // Omitir usuarios que no estuvieron en este ride

            var existingRating = await _context.RideRatings
                .AnyAsync(rr => rr.RideId == dto.RideId && rr.EvaluatorUserId == evaluatorUserId && rr.TargetUserId == item.TargetUserId);

            if (existingRating)
                continue; // Omitir calificaciones duplicadas

            var score = Enum.IsDefined(typeof(RideRatingScore), item.Score) ? item.Score : RideRatingScore.Neutral;

            newRatings.Add(new RideRating
            {
                RideId = dto.RideId,
                EvaluatorUserId = evaluatorUserId,
                TargetUserId = item.TargetUserId,
                Score = score,
                Comment = item.Comment?.Trim(),
                CreatedAt = DateTime.UtcNow
            });
        }

        if (newRatings.Count == 0)
            return Result<bool>.Fail("No se registraron calificaciones nuevas (posibles duplicados o usuarios no válidos).");

        _context.RideRatings.AddRange(newRatings);
        await _context.SaveChangesAsync();

        return Result<bool>.Ok(true);
    }

    public async Task<Result<UserRatingSummaryDto>> GetUserRatingSummaryAsync(Guid userId)
    {
        var ratings = await _context.RideRatings
            .AsNoTracking()
            .Where(rr => rr.TargetUserId == userId)
            .ToListAsync();

        if (ratings.Count == 0)
        {
            return Result<UserRatingSummaryDto>.Ok(new UserRatingSummaryDto
            {
                UserId = userId,
                AverageScore = 2.5,
                TotalRatingsReceived = 0,
                ReputationStatus = "Excelente",
                SearchDelaySeconds = 0
            });
        }

        var avgScore = Math.Round(ratings.Average(r => (int)r.Score), 2);
        
        string status;
        int delay;

        if (avgScore >= 2.5)
        {
            status = "Excelente";
            delay = 0;
        }
        else if (avgScore >= 2.0)
        {
            status = "Regular";
            delay = 5;
        }
        else
        {
            status = "Mala Puntuación";
            delay = 15;
        }

        return Result<UserRatingSummaryDto>.Ok(new UserRatingSummaryDto
        {
            UserId = userId,
            AverageScore = avgScore,
            TotalRatingsReceived = ratings.Count,
            ReputationStatus = status,
            SearchDelaySeconds = delay
        });
    }

    public async Task<int> GetDriverSearchDelaySecondsAsync(Guid driverUserId)
    {
        var ratings = await _context.RideRatings
            .AsNoTracking()
            .Where(rr => rr.TargetUserId == driverUserId)
            .Select(rr => (int)rr.Score)
            .ToListAsync();

        if (ratings.Count == 0)
            return 0;

        var avgScore = ratings.Average();

        if (avgScore >= 2.5) return 0;
        if (avgScore >= 2.0) return 5;
        return 15;
    }
}
