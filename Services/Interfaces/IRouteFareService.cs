using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IRouteFareService
{
    Task<Result<List<RouteFareResponseDto>>> GetAllFaresAsync();
    Task<Result<List<MissingRouteFareDto>>> GetMissingRouteFaresAsync();
    Task<Result<bool>> SaveFareAsync(SaveRouteFareDto dto, Guid userId);
    Task<Result<bool>> DeleteFareAsync(Guid fareId);
}
