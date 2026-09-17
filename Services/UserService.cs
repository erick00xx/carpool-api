using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Models;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class UserService : IUserService
{
    private readonly ApplicationDbContext _context;
    private readonly IJsonPeService _jsonPeService;

    public UserService(ApplicationDbContext context, IJsonPeService jsonPeService)
    {
        _context = context;
        _jsonPeService = jsonPeService;
    }

    public async Task<PagedResult<IEnumerable<UsersDto>>> GetUsersAsync(
        int pageNumber, int pageSize, string? fullName = null, string? email = null)
    {
        var query = _context.Users
            .Include(u => u.University)
            .AsNoTracking()
            .Where(u => 
                (string.IsNullOrEmpty(fullName) || u.FirstName.ToLower().Contains(fullName.ToLower()) || u.LastName.ToLower().Contains(fullName.ToLower())) &&
                (string.IsNullOrEmpty(email) || u.Email.ToLower().Contains(email.ToLower()))
            );
        var totalRecords = await query.CountAsync();
        
        var users = await query
            .OrderBy(u => u.FirstName)
                .ThenBy(u => u.LastName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(u => MapToDto(u))
            .ToListAsync();

        return PagedResult<IEnumerable<UsersDto>>.Ok(users, pageNumber, pageSize, totalRecords);
    }

    public async Task<Result<UserDto>> GetUserByIdAsync(Guid id)
    {
        var user = await _context.Users
            .Where(u => u.Id == id)
            .Select(u => new UserDto
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email,
                IsEmailVerified = u.IsEmailVerified,
                IsDriver = u.IsDriver,
                PhoneNumber = u.PhoneNumber,
                UniversityId = u.UniversityId,
                UniversityName = u.University != null ? u.University.Name : string.Empty,
                Driver = u.Drivers.Select(d => new DriverDto
                {
                    Id = d.Id,
                    CreatedAt = d.CreatedAt,
                    IsActive = d.IsActive,
                    LicenseNumber = d.LicenseNumber
                }).FirstOrDefault()
            }).FirstOrDefaultAsync();
        
        if (user?.Driver != null)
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

        return user != null ? Result<UserDto>.Ok(user) : Result<UserDto>.Fail("Usuario no encontrado");
    }

    public async Task<Result<bool>> CreateUserAsync(CreateUserDto dto)
    {
        var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (existingUser != null)
            return Result<bool>.Fail("Email is already registered");

        var user = new User
        {
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            PhoneNumber = dto.PhoneNumber,
            UniversityId = dto.UniversityId,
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

        if (dto.FirstName != null) user.FirstName = dto.FirstName;
        if (dto.LastName != null) user.LastName = dto.LastName;
        if (dto.PhoneNumber != null) user.PhoneNumber = dto.PhoneNumber;
        if (dto.UniversityId.HasValue) user.UniversityId = dto.UniversityId;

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

    private static UsersDto MapToDto(User user)
    {
        return new UsersDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            IsEmailVerified = user.IsEmailVerified,
            IsDriver = user.IsDriver,
            PhoneNumber = user.PhoneNumber,
            UniversityId = user.UniversityId,
            UniversityName = user.University?.Name ?? string.Empty
        };
    }
}
