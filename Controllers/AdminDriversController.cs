using CarpoolApi.DTOs;
using CarpoolApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/admin/drivers")]
public class AdminDriversController : ControllerBase
{
    private readonly IAdminDriverService _adminDriverService;

    public AdminDriversController(IAdminDriverService adminDriverService)
    {
        _adminDriverService = adminDriverService;
    }

    /// <summary>
    /// Registro individual de un nuevo conductor desde el panel administrativo (genera credenciales automáticas).
    /// </summary>
    [HttpPost("single")]
    [Authorize]
    [SwaggerOperation(Summary = "Panel Admin: Registra individualmente a un nuevo conductor y genera sus credenciales")]
    public async Task<IActionResult> RegisterSingleDriver([FromBody] AdminRegisterDriverDto dto)
    {
        var result = await _adminDriverService.RegisterSingleDriverAsync(dto);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Registro masivo de conductores mediante carga de archivo Excel/CSV desde el panel administrativo.
    /// </summary>
    [HttpPost("bulk")]
    [Authorize]
    [SwaggerOperation(Summary = "Panel Admin: Carga masiva de conductores vía archivo Excel/CSV con asignación opcional de convenio")]
    public async Task<IActionResult> RegisterBulkDrivers(IFormFile file, [FromQuery] Guid? agreementId = null)
    {
        var result = await _adminDriverService.RegisterBulkDriversAsync(file, agreementId);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.Error });

        if (!result.Value.IsSuccess)
            return BadRequest(result.Value);

        return Ok(result.Value);
    }

    /// <summary>
    /// Listado paginado y filtrado de credenciales e información de conductores para el panel administrativo.
    /// </summary>
    [HttpGet("credentials")]
    [Authorize]
    [SwaggerOperation(Summary = "Panel Admin: Obtiene el listado de credenciales e información de conductores con filtro por nombre/DNI, convenio o estudiantes conductores")]
    public async Task<IActionResult> GetDriverCredentials([FromQuery] DriverCredentialFilterDto filter)
    {
        var result = await _adminDriverService.GetDriverCredentialsAsync(filter);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        var response = new
        {
            data = result.Value,
            pagination = new
            {
                pageNumber = result.PageNumber,
                pageSize = result.PageSize,
                totalRecords = result.TotalRecords,
                totalPages = result.TotalPages,
                hasNextPage = result.HasNextPage,
                hasPreviousPage = result.HasPreviousPage
            }
        };

        return Ok(response);
    }
}
