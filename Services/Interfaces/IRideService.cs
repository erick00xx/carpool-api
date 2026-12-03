using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IRideService
{
    Task<Result<RideDetailDto>> GetRideDetailAsync(Guid rideId);
    Task<PagedResult<IEnumerable<RideListDto>>> GetRidesAsync(RideFilterDto filter);
    Task<PagedResult<IEnumerable<UserRideHistoryItemDto>>> GetUserRideHistoryAsync(Guid userId, UserRideHistoryFilterDto filter);
    Task<Result<UserRideHistoryDetailDto>> GetUserRideHistoryDetailAsync(Guid userId, Guid rideId);
    Task<Result<RideReportDto>> GetRidesReportAsync(RideReportFilterDto filter);
}