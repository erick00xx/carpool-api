using CarpoolApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class ValidationController : ControllerBase
{
    private readonly IJsonPeService _jsonPeService;

    public ValidationController(IJsonPeService jsonPeService)
    {
        _jsonPeService = jsonPeService;
    }

    /// <summary>
    /// Consulta y valida los datos de un DNI peruano ante RENIEC a través de json.pe.
    /// </summary>
    [HttpGet("dni/{dni}")]
    [Authorize]
    [SwaggerOperation(Summary = "Consulta datos de un DNI en RENIEC vía json.pe")]
    public async Task<IActionResult> ConsultarDni(string dni)
    {
        var result = await _jsonPeService.ConsultarDniAsync(dni);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    /// <summary>
    /// Consulta y valida la licencia de conducir en el MTC (vigencia, vencimiento, categoría) vía json.pe.
    /// </summary>
    [HttpGet("licencia/{dni}")]
    [Authorize]
    [SwaggerOperation(Summary = "Consulta y valida la licencia de conducir en el MTC vía json.pe")]
    public async Task<IActionResult> ConsultarLicencia(string dni)
    {
        var validation = await _jsonPeService.ValidarLicenciaConducirAsync(dni);
        if (!validation.IsValid)
            return BadRequest(validation);

        return Ok(validation);
    }

    /// <summary>
    /// Consulta los datos de un vehículo por su número de placa ante SUNARP vía json.pe.
    /// </summary>
    [HttpGet("placa/{placa}")]
    [Authorize]
    [SwaggerOperation(Summary = "Consulta datos del vehículo por número de placa en SUNARP vía json.pe")]
    public async Task<IActionResult> ConsultarPlaca(string placa)
    {
        var result = await _jsonPeService.ConsultarPlacaAsync(placa);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    /// <summary>
    /// Consulta el estado y vigencia del SOAT de un vehículo por su placa vía json.pe.
    /// </summary>
    [HttpGet("soat/{placa}")]
    [Authorize]
    [SwaggerOperation(Summary = "Consulta el estado y vigencia del SOAT por número de placa vía json.pe")]
    public async Task<IActionResult> ConsultarSoat(string placa)
    {
        var result = await _jsonPeService.ConsultarSoatAsync(placa);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }
}
