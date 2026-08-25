using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IRatingService
{
    Task<Result<bool>> SubmitDriverRatingAsync(Guid evaluatorUserId, CreateDriverRatingDto dto);
    Task<Result<bool>> SubmitPassengerRatingsAsync(Guid evaluatorUserId, CreateBatchPassengerRatingsDto dto);
    Task<Result<UserRatingSummaryDto>> GetUserRatingSummaryAsync(Guid userId);
    Task<int> GetDriverSearchDelaySecondsAsync(Guid driverUserId);
}
