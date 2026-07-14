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

        // Update the stop point properties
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
}