using CarpoolApi.DTOs;
using CarpoolApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AgreementsController : ControllerBase
{
    private readonly IAgreementService _agreementService;

    public AgreementsController(IAgreementService agreementService)
    {
        _agreementService = agreementService;
    }

    /// <summary>
    /// Obtiene el listado completo de convenios registrados (ej. Radio Taxi, Pavil, etc.).
    /// </summary>
    [HttpGet]
    [Authorize]
    [SwaggerOperation(Summary = "Obtiene el listado completo de convenios registrados de empresas de taxi/transporte")]
    public async Task<IActionResult> GetAgreements()
    {
        var result = await _agreementService.GetAgreementsAsync();
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Obtiene el detalle de un convenio por su ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize]
    [SwaggerOperation(Summary = "Obtiene el detalle de un convenio por su ID")]
    public async Task<IActionResult> GetAgreementById(Guid id)
    {
        var result = await _agreementService.GetAgreementByIdAsync(id);
        if (!result.IsSuccess)
            return NotFound(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Crea un nuevo convenio de transporte/empresa de taxis.
    /// </summary>
    [HttpPost]
    [Authorize]
    [SwaggerOperation(Summary = "Crea un nuevo convenio de transporte/empresa de taxis")]
    public async Task<IActionResult> CreateAgreement([FromBody] CreateAgreementDto dto)
    {
        var result = await _agreementService.CreateAgreementAsync(dto);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Actualiza la información de un convenio existente.
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize]
    [SwaggerOperation(Summary = "Actualiza un convenio existente")]
    public async Task<IActionResult> UpdateAgreement(Guid id, [FromBody] UpdateAgreementDto dto)
    {
        var result = await _agreementService.UpdateAgreementAsync(id, dto);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Desactiva o deshabilita un convenio por su ID.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize]
    [SwaggerOperation(Summary = "Desactiva o deshabilita un convenio por su ID")]
    public async Task<IActionResult> DeleteAgreement(Guid id)
    {
        var result = await _agreementService.DeleteAgreementAsync(id);
        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return Ok(new { message = "Convenio desactivado correctamente." });
    }
}
