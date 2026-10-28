using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services.Interfaces;

public interface IUniversityBusService
{
    // Consultas para estudiantes y usuarios
    Task<Result<List<UniversityBusDto>>> GetBusesByUniversityAsync(Guid universityId, string? routeName = null);
    Task<Result<UniversityBusDto>> GetBusByIdAsync(Guid busId);

    // Acciones del Chofer de Bus
    Task<Result<UniversityBusDto>> StartSharingLocationAsync(Guid busId, Guid driverUserId, StartSharingBusLocationDto? dto = null);
    Task<Result<UniversityBusDto>> StopSharingLocationAsync(Guid busId, Guid driverUserId);
    Task<Result<bool>> UpdateLocationAsync(Guid busId, Guid driverUserId, UpdateBusLocationDto dto);

    // Gestión Administrativa (Admin)
    Task<Result<UniversityBusDto>> CreateBusAsync(Guid universityId, CreateUniversityBusDto dto);
    Task<Result<UniversityBusDto>> UpdateBusAsync(Guid busId, UpdateUniversityBusDto dto);
    Task<Result<bool>> DeleteBusAsync(Guid busId);
    Task<Result<bool>> UpdateUserRolesAsync(Guid targetUserId, UpdateUserRolesDto dto);
}
