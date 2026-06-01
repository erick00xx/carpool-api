using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class UniversityService : IUniversityService
{
    private readonly ApplicationDbContext _context;

    public UniversityService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<List<UniversityDto>>> GetAllUniversitiesAsync()
    {

        var universities = await _context.Universities
            .Select(u => new UniversityDto
            {
                Id = u.Id,
                Name = u.Name,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        if (universities.Count == 0)
        {
            return Result<List<UniversityDto>>.Fail("No se encontraron universidades.");
        }

        return Result<List<UniversityDto>>.Ok(universities);
    }
}