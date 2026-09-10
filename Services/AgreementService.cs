using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Models;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class AgreementService : IAgreementService
{
    private readonly ApplicationDbContext _context;

    public AgreementService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<IEnumerable<AgreementDto>>> GetAgreementsAsync()
    {
        var agreements = await _context.Agreements
            .AsNoTracking()
            .Select(a => new AgreementDto
            {
                Id = a.Id,
                Name = a.Name,
                Description = a.Description,
                IsActive = a.IsActive,
                CreatedAt = a.CreatedAt,
                ActiveDriversCount = a.Drivers.Count(d => d.IsActive)
            })
            .OrderBy(a => a.Name)
            .ToListAsync();

        return Result<IEnumerable<AgreementDto>>.Ok(agreements);
    }

    public async Task<Result<AgreementDto>> GetAgreementByIdAsync(Guid id)
    {
        var agreement = await _context.Agreements
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AgreementDto
            {
                Id = a.Id,
                Name = a.Name,
                Description = a.Description,
                IsActive = a.IsActive,
                CreatedAt = a.CreatedAt,
                ActiveDriversCount = a.Drivers.Count(d => d.IsActive)
            })
            .FirstOrDefaultAsync();

        if (agreement == null)
            return Result<AgreementDto>.Fail("Convenio no encontrado.");

        return Result<AgreementDto>.Ok(agreement);
    }

    public async Task<Result<AgreementDto>> CreateAgreementAsync(CreateAgreementDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return Result<AgreementDto>.Fail("El nombre del convenio es obligatorio.");

        var exists = await _context.Agreements.AnyAsync(a => a.Name.ToLower() == dto.Name.Trim().ToLower());
        if (exists)
            return Result<AgreementDto>.Fail("Ya existe un convenio registrado con ese nombre.");

        var agreement = new Agreement
        {
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Agreements.Add(agreement);
        await _context.SaveChangesAsync();

        return Result<AgreementDto>.Ok(new AgreementDto
        {
            Id = agreement.Id,
            Name = agreement.Name,
            Description = agreement.Description,
            IsActive = agreement.IsActive,
            CreatedAt = agreement.CreatedAt,
            ActiveDriversCount = 0
        });
    }

    public async Task<Result<AgreementDto>> UpdateAgreementAsync(Guid id, UpdateAgreementDto dto)
    {
        var agreement = await _context.Agreements.FirstOrDefaultAsync(a => a.Id == id);
        if (agreement == null)
            return Result<AgreementDto>.Fail("Convenio no encontrado.");

        if (string.IsNullOrWhiteSpace(dto.Name))
            return Result<AgreementDto>.Fail("El nombre del convenio es obligatorio.");

        var nameExists = await _context.Agreements.AnyAsync(a => a.Id != id && a.Name.ToLower() == dto.Name.Trim().ToLower());
        if (nameExists)
            return Result<AgreementDto>.Fail("Ya existe otro convenio registrado con ese nombre.");

        agreement.Name = dto.Name.Trim();
        agreement.Description = dto.Description?.Trim();
        agreement.IsActive = dto.IsActive;
        agreement.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var activeCount = await _context.Drivers.CountAsync(d => d.AgreementId == id && d.IsActive);

        return Result<AgreementDto>.Ok(new AgreementDto
        {
            Id = agreement.Id,
            Name = agreement.Name,
            Description = agreement.Description,
            IsActive = agreement.IsActive,
            CreatedAt = agreement.CreatedAt,
            ActiveDriversCount = activeCount
        });
    }

    public async Task<Result<bool>> DeleteAgreementAsync(Guid id)
    {
        var agreement = await _context.Agreements.FirstOrDefaultAsync(a => a.Id == id);
        if (agreement == null)
            return Result<bool>.Fail("Convenio no encontrado.");

        agreement.IsActive = false;
        agreement.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Result<bool>.Ok(true);
    }
}
