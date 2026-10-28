using System.Security.Claims;
using CarpoolApi.DTOs;
using CarpoolApi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarpoolApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class NewsController : ControllerBase
{
    private readonly INewsService _newsService;

    public NewsController(INewsService newsService)
    {
        _newsService = newsService;
    }

    /// <summary>
    /// Obtiene el listado de noticias y comunicados paginado.
    /// Para estudiantes y conductores muestra las noticias activas ordenadas por importancia y fecha.
    /// Los administradores pueden consultar también noticias inactivas.
    /// </summary>
    [HttpGet]
    [SwaggerOperation(Summary = "Obtiene el listado paginado y filtrado de noticias y comunicados (UPT / General).")]
    public async Task<IActionResult> GetNews([FromQuery] NewsFilterDto filter)
    {
        var isAdmin = User.IsInRole("Admin");

        // Si el usuario no especificó universidad y no es admin buscando globalmente,
        // podemos contextualizar a su universidad registrada
        if (!filter.UniversityId.HasValue && !isAdmin)
        {
            var userUnivId = GetUserUniversityId();
            if (userUnivId.HasValue)
            {
                filter.UniversityId = userUnivId.Value;
            }
        }

        var result = await _newsService.GetNewsAsync(filter, isAdmin);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.Error });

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

    /// <summary>
    /// Obtiene el detalle completo de una noticia por su ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Obtiene el detalle completo de una noticia por su ID.")]
    public async Task<IActionResult> GetNewsById(Guid id)
    {
        var isAdmin = User.IsInRole("Admin");
        var result = await _newsService.GetNewsByIdAsync(id, isAdmin);
        if (!result.IsSuccess)
            return NotFound(new { error = result.Error });

        return Ok(result.Value);
    }

    /// <summary>
    /// Rol: Admin. Crea y publica una nueva noticia o comunicado.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [SwaggerOperation(Summary = "Rol: Admin. Crea y publica una nueva noticia o comunicado institucional.")]
    public async Task<IActionResult> CreateNews([FromBody] CreateNewsDto dto)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue)
            return Unauthorized(new { error = "Usuario no autenticado." });

        var userUnivId = GetUserUniversityId();
        var result = await _newsService.CreateNewsAsync(dto, userId.Value, userUnivId);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.Error });

        return CreatedAtAction(nameof(GetNewsById), new { id = result.Value.Id }, result.Value);
    }

    /// <summary>
    /// Rol: Admin. Actualiza una noticia existente.
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [SwaggerOperation(Summary = "Rol: Admin. Actualiza una noticia o comunicado existente.")]
    public async Task<IActionResult> UpdateNews(Guid id, [FromBody] UpdateNewsDto dto)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue)
            return Unauthorized(new { error = "Usuario no autenticado." });

        var result = await _newsService.UpdateNewsAsync(id, dto, userId.Value);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }

    /// <summary>
    /// Rol: Admin. Alterna el estado activo/inactivo (publicar/despublicar) de una noticia.
    /// </summary>
    [HttpPatch("{id:guid}/toggle-status")]
    [Authorize(Roles = "Admin")]
    [SwaggerOperation(Summary = "Rol: Admin. Alterna el estado activo/inactivo de una noticia.")]
    public async Task<IActionResult> ToggleNewsStatus(Guid id)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue)
            return Unauthorized(new { error = "Usuario no autenticado." });

        var result = await _newsService.ToggleNewsStatusAsync(id, userId.Value);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.Error });

        return Ok(new
        {
            success = true,
            isActive = result.Value,
            message = result.Value ? "Noticia activada/publicada exitosamente." : "Noticia desactivada/ocultada exitosamente."
        });
    }

    /// <summary>
    /// Rol: Admin. Desactiva o elimina permanentemente una noticia.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [SwaggerOperation(Summary = "Rol: Admin. Desactiva (soft-delete) o elimina permanentemente una noticia.")]
    public async Task<IActionResult> DeleteNews(Guid id, [FromQuery] bool permanent = false)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue)
            return Unauthorized(new { error = "Usuario no autenticado." });

        var result = await _newsService.DeleteNewsAsync(id, userId.Value, permanent);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.Error });

        return Ok(new
        {
            success = true,
            message = permanent ? "Noticia eliminada permanentemente del sistema." : "Noticia desactivada correctamente."
        });
    }

    // =========================================================================
    // HELPERS
    // =========================================================================

    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userIdClaim) && Guid.TryParse(userIdClaim, out var userId))
            return userId;

        return null;
    }

    private Guid? GetUserUniversityId()
    {
        var universityIdClaim = User.FindFirstValue("UniversityId");
        if (!string.IsNullOrEmpty(universityIdClaim) && Guid.TryParse(universityIdClaim, out var universityId))
            return universityId;

        return null;
    }
}
