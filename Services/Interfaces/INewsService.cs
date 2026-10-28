using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services.Interfaces;

public interface INewsService
{
    /// <summary>
    /// Obtiene noticias paginadas aplicando filtros por texto, categoría, universidad o importancia.
    /// Para estudiantes solo devuelve noticias activas; para admin permite consultar todas.
    /// </summary>
    Task<PagedResult<IEnumerable<NewsDto>>> GetNewsAsync(NewsFilterDto filter, bool isAdmin = false);

    /// <summary>
    /// Obtiene el detalle de una noticia por su identificador único.
    /// </summary>
    Task<Result<NewsDto>> GetNewsByIdAsync(Guid id, bool isAdmin = false);

    /// <summary>
    /// Crea una nueva noticia en el sistema (Admin / UPT).
    /// </summary>
    Task<Result<NewsDto>> CreateNewsAsync(CreateNewsDto dto, Guid createdByUserId, Guid? userUniversityId = null);

    /// <summary>
    /// Actualiza una noticia existente (Admin / UPT).
    /// </summary>
    Task<Result<NewsDto>> UpdateNewsAsync(Guid id, UpdateNewsDto dto, Guid updatedByUserId);

    /// <summary>
    /// Alterna el estado activo/inactivo (publicar/despublicar) de una noticia.
    /// </summary>
    Task<Result<bool>> ToggleNewsStatusAsync(Guid id, Guid updatedByUserId);

    /// <summary>
    /// Desactiva lógicamente (o elimina físicamente si permanent es true) una noticia.
    /// </summary>
    Task<Result<bool>> DeleteNewsAsync(Guid id, Guid updatedByUserId, bool permanent = false);
}
