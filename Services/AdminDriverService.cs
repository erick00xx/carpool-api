using System.Security.Cryptography;
using System.Text;
using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Models;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class AdminDriverService : IAdminDriverService
{
    private readonly ApplicationDbContext _context;

    public AdminDriverService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<AdminDriverCredentialDto>> RegisterSingleDriverAsync(AdminRegisterDriverDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Dni))
            return Result<AdminDriverCredentialDto>.Fail("El DNI es obligatorio.");

        if (string.IsNullOrWhiteSpace(dto.Email))
            return Result<AdminDriverCredentialDto>.Fail("El correo electrónico es obligatorio.");

        if (dto.AgreementId.HasValue)
        {
            var agreementExists = await _context.Agreements.AnyAsync(a => a.Id == dto.AgreementId.Value && a.IsActive);
            if (!agreementExists)
                return Result<AdminDriverCredentialDto>.Fail("El convenio especificado no existe o no está activo.");
        }

        // Generar clave aleatoria simple de 6 caracteres (Ej: Rx4928)
        var tempPassword = GenerateSimplePassword();
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(tempPassword);

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var user = new User
            {
                FirstName = dto.FirstName.Trim(),
                LastName = dto.LastName.Trim(),
                Email = dto.Email.Trim(),
                Dni = dto.Dni.Trim(),
                PasswordHash = passwordHash,
                IsDriver = true,
                UniversityId = null,
                IsActive = true,
                IsEmailVerified = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var driver = new Driver
            {
                UserId = user.Id,
                LicenseNumber = dto.LicenseNumber.Trim(),
                AgreementId = dto.AgreementId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Drivers.Add(driver);
            await _context.SaveChangesAsync();

            var vehicle = new Vehicle
            {
                DriverId = driver.Id,
                PlateNumber = dto.PlateNumber.Trim(),
                Brand = dto.Brand.Trim(),
                Model = dto.Model.Trim(),
                Color = dto.Color.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Vehicles.Add(vehicle);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            string? agreementName = null;
            if (dto.AgreementId.HasValue)
            {
                agreementName = await _context.Agreements
                    .Where(a => a.Id == dto.AgreementId.Value)
                    .Select(a => a.Name)
                    .FirstOrDefaultAsync();
            }

            var credentialDto = new AdminDriverCredentialDto
            {
                UserId = user.Id,
                DriverId = driver.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Dni = user.Dni,
                Email = user.Email,
                TempPassword = tempPassword,
                LicenseNumber = driver.LicenseNumber,
                VehiclePlate = vehicle.PlateNumber,
                VehicleInfo = $"{vehicle.Brand} {vehicle.Model} ({vehicle.Color})",
                AgreementId = dto.AgreementId,
                AgreementName = agreementName,
                IsStudentDriver = false,
                CreatedAt = user.CreatedAt
            };

            return Result<AdminDriverCredentialDto>.Ok(credentialDto);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return Result<AdminDriverCredentialDto>.Fail($"Error al registrar el conductor: {ex.Message}");
        }
    }

    public async Task<Result<BulkDriverRegistrationResultDto>> RegisterBulkDriversAsync(IFormFile file, Guid? agreementId)
    {
        if (file == null || file.Length == 0)
            return Result<BulkDriverRegistrationResultDto>.Fail("No se ha proporcionado ningún archivo para procesar.");

        if (agreementId.HasValue)
        {
            var agreementExists = await _context.Agreements.AnyAsync(a => a.Id == agreementId.Value && a.IsActive);
            if (!agreementExists)
                return Result<BulkDriverRegistrationResultDto>.Fail("El convenio especificado no existe o no está activo.");
        }

        var result = new BulkDriverRegistrationResultDto();
        var lines = new List<string>();

        using (var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8))
        {
            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (!string.IsNullOrWhiteSpace(line))
                    lines.Add(line);
            }
        }

        if (lines.Count == 0)
            return Result<BulkDriverRegistrationResultDto>.Fail("El archivo está vacío.");

        // Omitir cabecera si la primera línea contiene 'nombres' o 'dni'
        int startRow = 0;
        if (lines[0].ToLower().Contains("nombre") || lines[0].ToLower().Contains("dni") || lines[0].ToLower().Contains("correo"))
        {
            startRow = 1;
        }

        result.TotalProcessed = lines.Count - startRow;

        for (int i = startRow; i < lines.Count; i++)
        {
            var rowIndex = i + 1;
            var rawLine = lines[i];

            // Soportar delimitadores por coma, punto y coma o tabulación
            char delimiter = rawLine.Contains('\t') ? '\t' : rawLine.Contains(';') ? ';' : ',';
            var parts = rawLine.Split(delimiter).Select(p => p.Trim('"').Trim()).ToArray();

            if (parts.Length < 9)
            {
                result.FailedCount++;
                result.Errors.Add(new DriverValidationErrorDto
                {
                    RowIndex = rowIndex,
                    ErrorMessage = $"Formato de fila inválido. Se requieren 9 columnas (Nombres, Apellidos, Correo, DNI, Licencia, Placa, Marca, Modelo, Color)."
                });
                continue;
            }

            var singleDto = new AdminRegisterDriverDto
            {
                FirstName = parts[0],
                LastName = parts[1],
                Email = parts[2],
                Dni = parts[3],
                LicenseNumber = parts[4],
                PlateNumber = parts[5],
                Brand = parts[6],
                Model = parts[7],
                Color = parts[8],
                AgreementId = agreementId
            };

            var registerResult = await RegisterSingleDriverAsync(singleDto);

            if (registerResult.IsSuccess)
            {
                result.SuccessfulCount++;
                result.Credentials.Add(registerResult.Value);
            }
            else
            {
                result.FailedCount++;
                result.Errors.Add(new DriverValidationErrorDto
                {
                    RowIndex = rowIndex,
                    Dni = singleDto.Dni,
                    FullName = $"{singleDto.FirstName} {singleDto.LastName}".Trim(),
                    ErrorMessage = registerResult.Error
                });
            }
        }

        return Result<BulkDriverRegistrationResultDto>.Ok(result);
    }

    public async Task<PagedResult<IEnumerable<AdminDriverCredentialDto>>> GetDriverCredentialsAsync(DriverCredentialFilterDto filter)
    {
        var query = _context.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Agreement)
            .Include(d => d.Vehicles)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(d =>
                (d.User.Dni != null && d.User.Dni.ToLower().Contains(term)) ||
                d.User.FirstName.ToLower().Contains(term) ||
                d.User.LastName.ToLower().Contains(term) ||
                d.User.Email.ToLower().Contains(term) ||
                d.LicenseNumber.ToLower().Contains(term) ||
                d.Vehicles.Any(v => v.PlateNumber.ToLower().Contains(term))
            );
        }

        if (filter.AgreementId.HasValue)
        {
            query = query.Where(d => d.AgreementId == filter.AgreementId.Value);
        }

        if (filter.IsStudentDriver.HasValue)
        {
            if (filter.IsStudentDriver.Value)
                query = query.Where(d => d.User.UniversityId != null);
            else
                query = query.Where(d => d.User.UniversityId == null);
        }

        query = query.OrderByDescending(d => d.CreatedAt);

        var totalRecords = await query.CountAsync();
        var pageNumber = filter.PageNumber < 1 ? 1 : filter.PageNumber;
        var pageSize = filter.PageSize < 1 ? 10 : filter.PageSize;

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new AdminDriverCredentialDto
            {
                UserId = d.UserId,
                DriverId = d.Id,
                FirstName = d.User.FirstName,
                LastName = d.User.LastName,
                Dni = d.User.Dni ?? string.Empty,
                Email = d.User.Email,
                TempPassword = "[Protegido]",
                LicenseNumber = d.LicenseNumber,
                VehiclePlate = d.Vehicles.FirstOrDefault() != null ? d.Vehicles.FirstOrDefault()!.PlateNumber : string.Empty,
                VehicleInfo = d.Vehicles.FirstOrDefault() != null ? $"{d.Vehicles.FirstOrDefault()!.Brand} {d.Vehicles.FirstOrDefault()!.Model} ({d.Vehicles.FirstOrDefault()!.Color})" : string.Empty,
                AgreementId = d.AgreementId,
                AgreementName = d.Agreement != null ? d.Agreement.Name : null,
                IsStudentDriver = d.User.UniversityId != null,
                CreatedAt = d.CreatedAt
            })
            .ToListAsync();

        return PagedResult<IEnumerable<AdminDriverCredentialDto>>.Ok(items, pageNumber, pageSize, totalRecords);
    }

    private static string GenerateSimplePassword()
    {
        var randomNum = RandomNumberGenerator.GetInt32(1000, 9999);
        return $"Rx{randomNum}";
    }
}
