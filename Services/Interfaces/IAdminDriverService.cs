using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IAdminDriverService
{
    Task<Result<AdminDriverCredentialDto>> RegisterSingleDriverAsync(AdminRegisterDriverDto dto);
    Task<Result<BulkDriverRegistrationResultDto>> RegisterBulkDriversAsync(IFormFile file, Guid? agreementId);
    Task<PagedResult<IEnumerable<AdminDriverCredentialDto>>> GetDriverCredentialsAsync(DriverCredentialFilterDto filter);
}
