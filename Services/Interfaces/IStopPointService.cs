using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IStopPointService
{
    Task<Result<bool>> CreateStopPointAsync(StopPointCreateDto dto);
    Task<Result<bool>> UpdateStopPointAsync(Guid id, StopPointUpdateDto dto);
    Task<Result<bool>> DeleteStopPointAsync(Guid id);
    Task<Result<StopPointsDto?>> GetStopPointByIdAsync(Guid id);
    Task<Result<IEnumerable<StopPointsDto>>> GetAllStopPointsAsync();

    // Refactored Admin Endpoints (Unpaginated List & Full Detail)
    Task<Result<IEnumerable<StopPointListDto>>> GetStopPointsAsync(StopPointFilterDto filter);
    Task<Result<StopPointDetailDto>> GetStopPointDetailAsync(Guid id);
}