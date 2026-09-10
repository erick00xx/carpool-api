using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IAgreementService
{
    Task<Result<IEnumerable<AgreementDto>>> GetAgreementsAsync();
    Task<Result<AgreementDto>> GetAgreementByIdAsync(Guid id);
    Task<Result<AgreementDto>> CreateAgreementAsync(CreateAgreementDto dto);
    Task<Result<AgreementDto>> UpdateAgreementAsync(Guid id, UpdateAgreementDto dto);
    Task<Result<bool>> DeleteAgreementAsync(Guid id);
}
