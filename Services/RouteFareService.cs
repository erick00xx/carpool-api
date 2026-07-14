using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Models;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class RouteFareService : IRouteFareService
{
    private readonly ApplicationDbContext _context;

    public RouteFareService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<List<RouteFareResponseDto>>> GetAllFaresAsync()
    {
        var fares = await _context.RouteFares
            .AsNoTracking()
            .Select(rf => new RouteFareResponseDto
            {
                Id = rf.Id,
                OriginStopPointId = rf.OriginStopPointId,
                OriginStopPointName = rf.OriginStopPoint.Name,
                DestinationStopPointId = rf.DestinationStopPointId,
                DestinationStopPointName = rf.DestinationStopPoint.Name,
                Price = rf.Price
            })
            .ToListAsync();

        return Result<List<RouteFareResponseDto>>.Ok(fares);
    }

    public async Task<Result<List<MissingRouteFareDto>>> GetMissingRouteFaresAsync()
    {
        var activePickups = await _context.StopPoints
            .AsNoTracking()
            .Where(sp => sp.IsActive && sp.IsPickupPoint)
            .ToListAsync();

        var activeDropoffs = await _context.StopPoints
            .AsNoTracking()
            .Where(sp => sp.IsActive && sp.IsDropoffPoint)
            .ToListAsync();

        var existingFares = await _context.RouteFares
            .AsNoTracking()
            .Select(rf => new { rf.OriginStopPointId, rf.DestinationStopPointId })
            .ToListAsync();

        var existingSet = existingFares.Select(f => new Tuple<Guid, Guid>(f.OriginStopPointId, f.DestinationStopPointId)).ToHashSet();

        var missingFares = new List<MissingRouteFareDto>();

        foreach (var pickup in activePickups)
        {
            foreach (var dropoff in activeDropoffs)
            {
                if (pickup.Id == dropoff.Id)
                    continue; // No cobramos ir del mismo punto al mismo punto

                var routeKey = new Tuple<Guid, Guid>(pickup.Id, dropoff.Id);

                if (!existingSet.Contains(routeKey))
                {
                    missingFares.Add(new MissingRouteFareDto
                    {
                        OriginStopPointId = pickup.Id,
                        OriginStopPointName = pickup.Name,
                        DestinationStopPointId = dropoff.Id,
                        DestinationStopPointName = dropoff.Name
                    });
                }
            }
        }

        return Result<List<MissingRouteFareDto>>.Ok(missingFares);
    }

    public async Task<Result<bool>> SaveFareAsync(SaveRouteFareDto dto, Guid userId)
    {
        if (dto.Price <= 0)
            return Result<bool>.Fail("El precio debe ser un valor positivo mayor a cero.");

        var originExists = await _context.StopPoints.AnyAsync(sp => sp.Id == dto.OriginStopPointId && sp.IsActive && sp.IsPickupPoint);
        if (!originExists)
            return Result<bool>.Fail("El paradero de origen no es válido, no está activo o no es un punto de recogida.");

        var destinationExists = await _context.StopPoints.AnyAsync(sp => sp.Id == dto.DestinationStopPointId && sp.IsActive && sp.IsDropoffPoint);
        if (!destinationExists)
            return Result<bool>.Fail("El paradero de destino no es válido, no está activo o no es un punto de llegada.");

        var existingFare = await _context.RouteFares
            .FirstOrDefaultAsync(rf => rf.OriginStopPointId == dto.OriginStopPointId && rf.DestinationStopPointId == dto.DestinationStopPointId);

        if (existingFare != null)
        {
            existingFare.Price = dto.Price;
            existingFare.UpdatedAt = DateTime.UtcNow;
            existingFare.UpdatedBy = userId;
        }
        else
        {
            var newFare = new RouteFare
            {
                OriginStopPointId = dto.OriginStopPointId,
                DestinationStopPointId = dto.DestinationStopPointId,
                Price = dto.Price,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
            };
            _context.RouteFares.Add(newFare);
        }

        await _context.SaveChangesAsync();
        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> DeleteFareAsync(Guid fareId)
    {
        var fare = await _context.RouteFares.FirstOrDefaultAsync(rf => rf.Id == fareId);
        if (fare == null)
            return Result<bool>.Fail("La tarifa no existe.");

        _context.RouteFares.Remove(fare);
        await _context.SaveChangesAsync();
        return Result<bool>.Ok(true);
    }
}
