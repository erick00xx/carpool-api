using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IRideService
{
    Task<Result<RideDetailDto>> GetRideDetailAsync(Guid rideId);
    Task<PagedResult<IEnumerable<RideListDto>>> GetRidesAsync(RideFilterDto filter);
}