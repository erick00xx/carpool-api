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
    private readonly IJsonPeService _jsonPeService;

    public AdminDriverService(ApplicationDbContext context, IJsonPeService jsonPeService)
    {
        _context = context;
        _jsonPeService = jsonPeService;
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

        // Validar licencia de conducir en MTC mediante json.pe
        var licenseValidation = await _jsonPeService.ValidarLicenciaConducirAsync(dto.Dni.Trim());
        if (!licenseValidation.IsValid)
            return Result<AdminDriverCredentialDto>.Fail(licenseValidation.ErrorMessage ?? "[Validación json.pe]: Licencia de conducir no válida o no vigente.");

        var plateNumber = dto.PlateNumber.Trim().ToUpper();
        if (string.IsNullOrWhiteSpace(plateNumber))
            return Result<AdminDriverCredentialDto>.Fail("La placa del vehículo es obligatoria.");

        // Validar placa vehicular en SUNARP mediante json.pe
        var placaResult = await _jsonPeService.ConsultarPlacaAsync(plateNumber);
        if (!placaResult.IsSuccess)
            return Result<AdminDriverCredentialDto>.Fail(placaResult.Error ?? "[Validación json.pe]: Placa vehicular no válida o no registrada en SUNARP.");

        var plateExists = await _context.Vehicles.AnyAsync(v => v.PlateNumber == plateNumber && v.IsActive);
        if (plateExists)
            return Result<AdminDriverCredentialDto>.Fail("El vehículo con esa placa ya se encuentra registrado en el sistema.");

        var finalLicenseNumber = !string.IsNullOrWhiteSpace(licenseValidation.LicenseNumber)
            ? licenseValidation.LicenseNumber
            : dto.LicenseNumber.Trim();

        var brand = !string.IsNullOrWhiteSpace(placaResult.Value?.Marca) ? placaResult.Value.Marca : dto.Brand.Trim();
        var model = !string.IsNullOrWhiteSpace(placaResult.Value?.Modelo) ? placaResult.Value.Modelo : dto.Model.Trim();
        var color = !string.IsNullOrWhiteSpace(placaResult.Value?.Color) ? placaResult.Value.Color : dto.Color.Trim();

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
                LicenseNumber = finalLicenseNumber,
                AgreementId = dto.AgreementId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Drivers.Add(driver);
            await _context.SaveChangesAsync();

            var vehicle = new Vehicle
            {
                DriverId = driver.Id,
                PlateNumber = plateNumber,
                Brand = brand,
                Model = model,
                Color = color,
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

        string? agreementName = null;
        if (agreementId.HasValue)
        {
            agreementName = await _context.Agreements
                .Where(a => a.Id == agreementId.Value)
                .Select(a => a.Name)
                .FirstOrDefaultAsync();
        }

        var pendingRecords = new List<(int RowIndex, AdminRegisterDriverDto Dto, string LicenseNumber, string Brand, string Model, string Color, string TempPassword, string PasswordHash)>();
        var seenDnis = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenPlates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // FASE 1: Validación previa de todas las filas (sin escribir nada en la base de datos)
        for (int i = startRow; i < lines.Count; i++)
        {
            var rowIndex = i + 1;
            var rawLine = lines[i];

            // Soportar delimitadores por coma, punto y coma o tabulación
            char delimiter = rawLine.Contains('\t') ? '\t' : rawLine.Contains(';') ? ';' : ',';
            var parts = rawLine.Split(delimiter).Select(p => p.Trim('"').Trim()).ToArray();

            if (parts.Length < 9)
            {
                result.Errors.Add(new DriverValidationErrorDto
                {
                    RowIndex = rowIndex,
                    ErrorMessage = "Formato de fila inválido. Se requieren 9 columnas (Nombres, Apellidos, Correo, DNI, Licencia, Placa, Marca, Modelo, Color)."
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
                PlateNumber = parts[5].ToUpper(),
                Brand = parts[6],
                Model = parts[7],
                Color = parts[8],
                AgreementId = agreementId
            };

            var fullName = $"{singleDto.FirstName} {singleDto.LastName}".Trim();

            // Validaciones básicas de campos vacíos
            if (string.IsNullOrWhiteSpace(singleDto.Dni))
            {
                result.Errors.Add(new DriverValidationErrorDto { RowIndex = rowIndex, FullName = fullName, ErrorMessage = "El DNI es obligatorio." });
                continue;
            }

            if (string.IsNullOrWhiteSpace(singleDto.Email))
            {
                result.Errors.Add(new DriverValidationErrorDto { RowIndex = rowIndex, Dni = singleDto.Dni, FullName = fullName, ErrorMessage = "El correo electrónico es obligatorio." });
                continue;
            }

            if (string.IsNullOrWhiteSpace(singleDto.PlateNumber))
            {
                result.Errors.Add(new DriverValidationErrorDto { RowIndex = rowIndex, Dni = singleDto.Dni, FullName = fullName, ErrorMessage = "La placa del vehículo es obligatoria." });
                continue;
            }

            // Validar unicidad dentro del mismo archivo
            if (!seenDnis.Add(singleDto.Dni))
            {
                result.Errors.Add(new DriverValidationErrorDto { RowIndex = rowIndex, Dni = singleDto.Dni, FullName = fullName, ErrorMessage = "DNI duplicado dentro del mismo archivo." });
                continue;
            }

            if (!seenEmails.Add(singleDto.Email))
            {
                result.Errors.Add(new DriverValidationErrorDto { RowIndex = rowIndex, Dni = singleDto.Dni, FullName = fullName, ErrorMessage = "Correo electrónico duplicado dentro del mismo archivo." });
                continue;
            }

            if (!seenPlates.Add(singleDto.PlateNumber))
            {
                result.Errors.Add(new DriverValidationErrorDto { RowIndex = rowIndex, Dni = singleDto.Dni, FullName = fullName, ErrorMessage = "Placa vehicular duplicada dentro del mismo archivo." });
                continue;
            }

            // Validar si ya existe en la base de datos
            var dniExists = await _context.Users.AnyAsync(u => u.Dni == singleDto.Dni);
            if (dniExists)
            {
                result.Errors.Add(new DriverValidationErrorDto { RowIndex = rowIndex, Dni = singleDto.Dni, FullName = fullName, ErrorMessage = "El DNI ya se encuentra registrado en el sistema." });
                continue;
            }

            var emailExists = await _context.Users.AnyAsync(u => u.Email.ToLower() == singleDto.Email.ToLower());
            if (emailExists)
            {
                result.Errors.Add(new DriverValidationErrorDto { RowIndex = rowIndex, Dni = singleDto.Dni, FullName = fullName, ErrorMessage = "El correo ya se encuentra registrado en el sistema." });
                continue;
            }

            var plateExists = await _context.Vehicles.AnyAsync(v => v.PlateNumber == singleDto.PlateNumber && v.IsActive);
            if (plateExists)
            {
                result.Errors.Add(new DriverValidationErrorDto { RowIndex = rowIndex, Dni = singleDto.Dni, FullName = fullName, ErrorMessage = "El vehículo con esa placa ya se encuentra registrado en el sistema." });
                continue;
            }

            // Validar licencia de conducir en MTC mediante json.pe
            var licenseValidation = await _jsonPeService.ValidarLicenciaConducirAsync(singleDto.Dni);
            if (!licenseValidation.IsValid)
            {
                result.Errors.Add(new DriverValidationErrorDto
                {
                    RowIndex = rowIndex,
                    Dni = singleDto.Dni,
                    FullName = fullName,
                    ErrorMessage = licenseValidation.ErrorMessage ?? "[Validación json.pe]: Licencia de conducir no válida o no vigente."
                });
                continue;
            }

            // Validar placa vehicular en SUNARP mediante json.pe
            var placaResult = await _jsonPeService.ConsultarPlacaAsync(singleDto.PlateNumber);
            if (!placaResult.IsSuccess)
            {
                result.Errors.Add(new DriverValidationErrorDto
                {
                    RowIndex = rowIndex,
                    Dni = singleDto.Dni,
                    FullName = fullName,
                    ErrorMessage = placaResult.Error ?? "[Validación json.pe]: Placa vehicular no válida o no registrada en SUNARP."
                });
                continue;
            }

            var finalLicenseNumber = !string.IsNullOrWhiteSpace(licenseValidation.LicenseNumber)
                ? licenseValidation.LicenseNumber
                : singleDto.LicenseNumber.Trim();

            var brand = !string.IsNullOrWhiteSpace(placaResult.Value?.Marca) ? placaResult.Value.Marca : singleDto.Brand.Trim();
            var model = !string.IsNullOrWhiteSpace(placaResult.Value?.Modelo) ? placaResult.Value.Modelo : singleDto.Model.Trim();
            var color = !string.IsNullOrWhiteSpace(placaResult.Value?.Color) ? placaResult.Value.Color : singleDto.Color.Trim();

            var tempPassword = GenerateSimplePassword();
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(tempPassword);

            pendingRecords.Add((rowIndex, singleDto, finalLicenseNumber, brand, model, color, tempPassword, passwordHash));
        }

        // FASE 2: Política 'Todo o Nada'
        // Si hay al menos un error en el archivo, se cancela todo y NO se registra ningún conductor
        if (result.Errors.Count > 0)
        {
            result.IsSuccess = false;
            result.Message = $"Operación 'Todo o Nada': Se detectaron {result.Errors.Count} error(es) en el archivo. Ningún conductor fue registrado. Revisa la lista de errores para corregirlos.";
            result.FailedCount = result.Errors.Count;
            result.SuccessfulCount = 0;
            result.Credentials = new List<AdminDriverCredentialDto>();

            return Result<BulkDriverRegistrationResultDto>.Ok(result);
        }

        // FASE 3: Si no hubo ningún error, guardamos todos los conductores en una sola transacción atómica
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            foreach (var item in pendingRecords)
            {
                var user = new User
                {
                    FirstName = item.Dto.FirstName.Trim(),
                    LastName = item.Dto.LastName.Trim(),
                    Email = item.Dto.Email.Trim(),
                    Dni = item.Dto.Dni.Trim(),
                    PasswordHash = item.PasswordHash,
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
                    LicenseNumber = item.LicenseNumber,
                    AgreementId = agreementId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Drivers.Add(driver);
                await _context.SaveChangesAsync();

                var vehicle = new Vehicle
                {
                    DriverId = driver.Id,
                    PlateNumber = item.Dto.PlateNumber,
                    Brand = item.Brand,
                    Model = item.Model,
                    Color = item.Color,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Vehicles.Add(vehicle);
                await _context.SaveChangesAsync();

                result.Credentials.Add(new AdminDriverCredentialDto
                {
                    UserId = user.Id,
                    DriverId = driver.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Dni = user.Dni,
                    Email = user.Email,
                    TempPassword = item.TempPassword,
                    LicenseNumber = driver.LicenseNumber,
                    VehiclePlate = vehicle.PlateNumber,
                    VehicleInfo = $"{vehicle.Brand} {vehicle.Model} ({vehicle.Color})",
                    AgreementId = agreementId,
                    AgreementName = agreementName,
                    IsStudentDriver = false,
                    CreatedAt = user.CreatedAt
                });
            }

            await transaction.CommitAsync();

            result.IsSuccess = true;
            result.Message = $"Operación 'Todo o Nada' exitosa. Se registraron {pendingRecords.Count} conductores satisfactoriamente.";
            result.SuccessfulCount = pendingRecords.Count;
            result.FailedCount = 0;

            return Result<BulkDriverRegistrationResultDto>.Ok(result);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return Result<BulkDriverRegistrationResultDto>.Fail($"Error al guardar los registros masivos: {ex.Message}");
        }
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
