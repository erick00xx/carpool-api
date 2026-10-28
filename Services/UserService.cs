using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Models;
using CarpoolApi.Services.Interfaces;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class UserService : IUserService
{
    private readonly ApplicationDbContext _context;
    private readonly IJsonPeService _jsonPeService;
    private readonly IFileStorageService _fileStorageService;

    public UserService(
        ApplicationDbContext context, 
        IJsonPeService jsonPeService,
        IFileStorageService fileStorageService)
    {
        _context = context;
        _jsonPeService = jsonPeService;
        _fileStorageService = fileStorageService;
    }

    public async Task<PagedResult<IEnumerable<UsersDto>>> GetUsersAsync(
        int pageNumber, int pageSize, string? fullName = null, string? email = null)
    {
        var query = _context.Users
            .Include(u => u.University)
            .Include(u => u.Drivers)
            .AsNoTracking()
            .Where(u => 
                (string.IsNullOrEmpty(fullName) || u.FirstName.ToLower().Contains(fullName.ToLower()) || u.LastName.ToLower().Contains(fullName.ToLower())) &&
                (string.IsNullOrEmpty(email) || u.Email.ToLower().Contains(email.ToLower()))
            );
        var totalRecords = await query.CountAsync();
        
        var userEntities = await query
            .OrderBy(u => u.FirstName)
                .ThenBy(u => u.LastName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var users = userEntities.Select(u => MapToDto(u)).ToList();

        return PagedResult<IEnumerable<UsersDto>>.Ok(users, pageNumber, pageSize, totalRecords);
    }

    public async Task<Result<UserDto>> GetUserByIdAsync(Guid id)
    {
        var userEntity = await _context.Users
            .Include(u => u.University)
            .Include(u => u.Drivers)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (userEntity == null)
            return Result<UserDto>.Fail("Usuario no encontrado");

        bool hasAgreement = userEntity.Drivers != null && userEntity.Drivers.Any(d => d.IsActive && d.AgreementId.HasValue);
        bool isInternal = userEntity.IsDriver && userEntity.UniversityId.HasValue && !hasAgreement;
        bool isExternal = userEntity.IsDriver && (hasAgreement || !userEntity.UniversityId.HasValue);

        var roles = new List<string> { "User" };
        if (userEntity.IsAdmin) roles.Add("Admin");
        if (userEntity.IsBusDriver) roles.Add("BusDriver");
        if (isInternal) roles.Add("InternalDriver");
        if (isExternal) roles.Add("ExternalDriver");

        var driver = userEntity.Drivers?.FirstOrDefault(d => d.IsActive) ?? userEntity.Drivers?.FirstOrDefault();

        var user = new UserDto
        {
            Id = userEntity.Id,
            FirstName = userEntity.FirstName,
            LastName = userEntity.LastName,
            Email = userEntity.Email,
            IsEmailVerified = userEntity.IsEmailVerified,
            IsDriver = userEntity.IsDriver,
            IsAdmin = userEntity.IsAdmin,
            IsBusDriver = userEntity.IsBusDriver,
            IsInternalDriver = isInternal,
            IsExternalDriver = isExternal,
            Roles = roles,
            Dni = userEntity.Dni,
            PhoneNumber = userEntity.PhoneNumber,
            AuthProvider = userEntity.AuthProvider,
            ProfilePictureUrl = userEntity.ProfilePictureUrl,
            IsProfileComplete = userEntity.IsProfileComplete,
            UniversityId = userEntity.UniversityId,
            UniversityName = userEntity.University != null ? userEntity.University.Name : string.Empty,
            Driver = driver != null ? new DriverDto
            {
                Id = driver.Id,
                CreatedAt = driver.CreatedAt,
                IsActive = driver.IsActive,
                LicenseNumber = driver.LicenseNumber
            } : null
        };
        
        if (user.Driver != null)
        {
            var vehicle = await _context.Vehicles
                .Where(v => v.DriverId == user.Driver.Id)
                .Select(v => new VehicleDto
                {
                    Id = v.Id,
                    PlateNumber = v.PlateNumber,
                    Brand = v.Brand,
                    Model = v.Model,
                    Color = v.Color
                }).FirstOrDefaultAsync();
            
            user.Vehicle = vehicle;
        }

        return Result<UserDto>.Ok(user);
    }

    public async Task<Result<bool>> CreateUserAsync(CreateUserDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Email) || !dto.Email.Trim().EndsWith("@virtual.upt.pe", StringComparison.OrdinalIgnoreCase))
            return Result<bool>.Fail("Solo se permiten correos institucionales con dominio @virtual.upt.pe");

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
        if (existingUser != null)
            return Result<bool>.Fail("El correo electrónico ya está registrado.");

        if (!string.IsNullOrWhiteSpace(dto.Dni))
        {
            var dniTrimmed = dto.Dni.Trim();
            var existingDni = await _context.Users.FirstOrDefaultAsync(u => u.Dni == dniTrimmed);
            if (existingDni != null)
                return Result<bool>.Fail("El DNI ingresado ya se encuentra registrado.");
        }

        var user = new User
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Dni = string.IsNullOrWhiteSpace(dto.Dni) ? null : dto.Dni.Trim(),
            PhoneNumber = dto.PhoneNumber,
            UniversityId = dto.UniversityId,
            ProfilePictureUrl = dto.ProfilePictureUrl,
            AuthProvider = "Local",
            IsActive = true
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> UpdateUserAsync(Guid id, UpdateUserDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
            return Result<bool>.Fail("User not found");

        if (dto.FirstName != null) user.FirstName = dto.FirstName.Trim();
        if (dto.LastName != null) user.LastName = dto.LastName.Trim();
        if (dto.PhoneNumber != null) user.PhoneNumber = dto.PhoneNumber.Trim();
        if (dto.ProfilePictureUrl != null) user.ProfilePictureUrl = dto.ProfilePictureUrl.Trim();
        if (dto.UniversityId.HasValue) user.UniversityId = dto.UniversityId;

        if (!string.IsNullOrWhiteSpace(dto.Dni))
        {
            var dniTrimmed = dto.Dni.Trim();
            var dniExists = await _context.Users.AnyAsync(u => u.Dni == dniTrimmed && u.Id != id);
            if (dniExists)
                return Result<bool>.Fail("El DNI ya se encuentra registrado por otro usuario.");
            user.Dni = dniTrimmed;
        }

        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> DeleteUserAsync(Guid id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
            return Result<bool>.Fail("User not found");

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // 1. Obtain driver IDs for this user
            var driverIds = await _context.Drivers
                .Where(d => d.UserId == id)
                .Select(d => d.Id)
                .ToListAsync();

            // 2. Obtain ride IDs created by these drivers
            var rideIds = await _context.Rides
                .Where(r => r.DriverId.HasValue && driverIds.Contains(r.DriverId.Value))
                .Select(r => r.Id)
                .ToListAsync();

            // 3. Delete PasswordResetTokens for the user
            var resetTokens = await _context.PasswordResetTokens
                .Where(prt => prt.UserId == id)
                .ToListAsync();
            _context.PasswordResetTokens.RemoveRange(resetTokens);

            // 4. Delete RideRatings where user is evaluator, target, or rating is for user's rides
            var ratings = await _context.RideRatings
                .Where(rr => rr.EvaluatorUserId == id || rr.TargetUserId == id || rideIds.Contains(rr.RideId))
                .ToListAsync();
            _context.RideRatings.RemoveRange(ratings);

            // 5. Delete RidePassengers where user is passenger or passenger is in user's rides
            var passengers = await _context.RidePassengers
                .Where(rp => rp.UserId == id || rideIds.Contains(rp.RideId))
                .ToListAsync();
            _context.RidePassengers.RemoveRange(passengers);

            // 6. Delete Rides created by user's drivers
            if (rideIds.Count > 0)
            {
                var rides = await _context.Rides
                    .Where(r => rideIds.Contains(r.Id))
                    .ToListAsync();
                _context.Rides.RemoveRange(rides);
            }

            // 7. Delete Vehicles of user's drivers
            if (driverIds.Count > 0)
            {
                var vehicles = await _context.Vehicles
                    .Where(v => driverIds.Contains(v.DriverId))
                    .ToListAsync();
                _context.Vehicles.RemoveRange(vehicles);

                // 8. Delete Drivers
                var drivers = await _context.Drivers
                    .Where(d => driverIds.Contains(d.Id))
                    .ToListAsync();
                _context.Drivers.RemoveRange(drivers);
            }

            // 9. Delete User
            _context.Users.Remove(user);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Result<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return Result<bool>.Fail($"Error deleting user: {ex.Message}");
        }
    }

    public async Task<Result<BecomeDriverResponseDto>> BecomeDriverAsync(Guid userId, BecomeDriverDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return Result<BecomeDriverResponseDto>.Fail("Usuario no encontrado.");

        if (user.IsDriver)
            return Result<BecomeDriverResponseDto>.Fail("El usuario ya se encuentra registrado como conductor.");

        var dniToValidate = !string.IsNullOrWhiteSpace(dto.Dni) ? dto.Dni.Trim() : user.Dni?.Trim();
        if (string.IsNullOrWhiteSpace(dniToValidate))
            return Result<BecomeDriverResponseDto>.Fail("Debes proporcionar un número de DNI válido para verificar tu licencia.");

        // Validar licencia de conducir en MTC vía json.pe
        var licenseValidation = await _jsonPeService.ValidarLicenciaConducirAsync(dniToValidate);
        if (!licenseValidation.IsValid)
            return Result<BecomeDriverResponseDto>.Fail(licenseValidation.ErrorMessage ?? "[Validación json.pe]: Licencia de conducir no válida.");

        var plateNumber = dto.PlateNumber.Trim().ToUpper();
        if (string.IsNullOrWhiteSpace(plateNumber))
            return Result<BecomeDriverResponseDto>.Fail("La placa del vehículo es obligatoria.");

        // Validar placa vehicular en SUNARP vía json.pe
        var placaResult = await _jsonPeService.ConsultarPlacaAsync(plateNumber);
        if (!placaResult.IsSuccess)
            return Result<BecomeDriverResponseDto>.Fail(placaResult.Error ?? "[Validación json.pe]: Placa vehicular no válida o no registrada en SUNARP.");

        var plateExists = await _context.Vehicles.AnyAsync(v => v.PlateNumber == plateNumber && v.IsActive);
        if (plateExists)
            return Result<BecomeDriverResponseDto>.Fail("El vehículo con esa placa ya se encuentra registrado en el sistema.");

        var brand = !string.IsNullOrWhiteSpace(placaResult.Value?.Marca) ? placaResult.Value.Marca : dto.Brand.Trim();
        var model = !string.IsNullOrWhiteSpace(placaResult.Value?.Modelo) ? placaResult.Value.Modelo : dto.Model.Trim();
        var color = !string.IsNullOrWhiteSpace(placaResult.Value?.Color) ? placaResult.Value.Color : dto.Color.Trim();

        var licenseNumber = !string.IsNullOrWhiteSpace(licenseValidation.LicenseNumber)
            ? licenseValidation.LicenseNumber
            : $"Q{dniToValidate}";

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            user.IsDriver = true;
            user.Dni = dniToValidate;
            user.UpdatedAt = DateTime.UtcNow;

            var driver = new Driver
            {
                UserId = user.Id,
                LicenseNumber = licenseNumber,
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

            var response = new BecomeDriverResponseDto
            {
                UserId = user.Id,
                DriverId = driver.Id,
                VehicleId = vehicle.Id,
                FullName = $"{user.FirstName} {user.LastName}".Trim(),
                Dni = user.Dni,
                LicenseNumber = driver.LicenseNumber,
                LicenseCategory = licenseValidation.Category ?? string.Empty,
                LicenseExpirationDate = licenseValidation.ExpirationDate ?? string.Empty,
                PlateNumber = vehicle.PlateNumber,
                VehicleInfo = $"{vehicle.Brand} {vehicle.Model} ({vehicle.Color})",
                Message = "¡Felicidades! Tu licencia fue verificada exitosamente y ahora eres conductor activo."
            };

            return Result<BecomeDriverResponseDto>.Ok(response);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return Result<BecomeDriverResponseDto>.Fail($"Error al activar perfil de conductor: {ex.Message}");
        }
    }

    public async Task<Result<string>> UpdateProfilePictureAsync(Guid userId, IFormFile file)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return Result<string>.Fail("Usuario no encontrado.");

        try
        {
            // Si el usuario ya tenía una foto previa guardada localmente, la eliminamos del disco
            if (!string.IsNullOrWhiteSpace(user.ProfilePictureUrl))
            {
                await _fileStorageService.DeleteFileAsync(user.ProfilePictureUrl);
            }

            // Guardar nuevo archivo en subcarpeta "avatars"
            var fileUrl = await _fileStorageService.SaveFileAsync(file, "avatars");

            user.ProfilePictureUrl = fileUrl;
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Result<string>.Ok(fileUrl);
        }
        catch (Exception ex)
        {
            return Result<string>.Fail($"Error al subir la imagen: {ex.Message}");
        }
    }

    public async Task<Result<bool>> RemoveProfilePictureAsync(Guid userId)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return Result<bool>.Fail("Usuario no encontrado.");

        if (string.IsNullOrWhiteSpace(user.ProfilePictureUrl))
            return Result<bool>.Fail("El usuario no tiene una foto de perfil establecida.");

        // Eliminar archivo físico del disco si es local
        await _fileStorageService.DeleteFileAsync(user.ProfilePictureUrl);

        user.ProfilePictureUrl = null;
        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Result<bool>.Ok(true);
    }

    private static UsersDto MapToDto(User user)
    {
        bool hasAgreement = user.Drivers != null && user.Drivers.Any(d => d.IsActive && d.AgreementId.HasValue);
        bool isInternal = user.IsDriver && user.UniversityId.HasValue && !hasAgreement;
        bool isExternal = user.IsDriver && (hasAgreement || !user.UniversityId.HasValue);

        var roles = new List<string> { "User" };
        if (user.IsAdmin) roles.Add("Admin");
        if (user.IsBusDriver) roles.Add("BusDriver");
        if (isInternal) roles.Add("InternalDriver");
        if (isExternal) roles.Add("ExternalDriver");

        return new UsersDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            IsEmailVerified = user.IsEmailVerified,
            IsDriver = user.IsDriver,
            IsAdmin = user.IsAdmin,
            IsBusDriver = user.IsBusDriver,
            IsInternalDriver = isInternal,
            IsExternalDriver = isExternal,
            Roles = roles,
            Dni = user.Dni,
            PhoneNumber = user.PhoneNumber,
            AuthProvider = user.AuthProvider,
            ProfilePictureUrl = user.ProfilePictureUrl,
            IsProfileComplete = user.IsProfileComplete,
            UniversityId = user.UniversityId,
            UniversityName = user.University?.Name ?? string.Empty
        };
    }
}
