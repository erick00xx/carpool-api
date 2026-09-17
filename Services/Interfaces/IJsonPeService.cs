using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IJsonPeService
{
    Task<Result<JsonPeDniData>> ConsultarDniAsync(string dni);
    Task<Result<JsonPeLicenciaData>> ConsultarLicenciaAsync(string dni);
    Task<LicenseValidationResult> ValidarLicenciaConducirAsync(string dni);
    Task<Result<JsonPePlacaData>> ConsultarPlacaAsync(string placa);
    Task<Result<JsonPeSoatData>> ConsultarSoatAsync(string placa);
}
