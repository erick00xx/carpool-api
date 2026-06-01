using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IUniversityService
{
    Task<Result<List<UniversityDto>>> GetAllUniversitiesAsync();
}