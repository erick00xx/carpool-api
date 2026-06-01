using CarpoolApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UniversityController : ControllerBase
{
    private readonly IUniversityService _universityService;

    public UniversityController(IUniversityService universityService)
    {
        _universityService = universityService;
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetAllUniversities()
    {
        var result = await _universityService.GetAllUniversitiesAsync();
        if (!result.IsSuccess)
        {
            return StatusCode(500, result.Error);
        }
        return Ok(result.Value);
    }
}