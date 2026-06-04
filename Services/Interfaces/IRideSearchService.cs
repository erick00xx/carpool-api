using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IRideSearchService
{
    Task<Result<RideSearchResponse>> SearchRidesAsync(RideSearchRequest request, Guid userId, Guid universityId);
}