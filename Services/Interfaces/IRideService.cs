using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IRideService
{
    Task<Result<RideDto>> GetResultAsync(Guid rideId);
}