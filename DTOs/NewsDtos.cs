using System.ComponentModel.DataAnnotations;

namespace CarpoolApi.DTOs;

/// <summary>
/// DTO con la información de una noticia o comunicado para los estudiantes y la administración.
/// </summary>
public class NewsDto
{
    public Guid Id { get; set; }
    public Guid? UniversityId { get; set; }
    public string? UniversityName { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string? ExternalUrl { get; set; }
    public string? Category { get; set; }
    public bool IsImportant { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public string? AuthorName { get; set; }
}

/// <summary>
/// DTO para crear una nueva noticia o aviso (Admin/UPT).
/// </summary>
public class CreateNewsDto
{
    [Required(ErrorMessage = "El título es obligatorio.")]
    [MaxLength(200, ErrorMessage = "El título no puede exceder los 200 caracteres.")]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "El resumen no puede exceder los 500 caracteres.")]
    public string? Summary { get; set; }

    [Required(ErrorMessage = "El contenido de la noticia es obligatorio.")]
    public string Content { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "La URL de la imagen no puede exceder los 500 caracteres.")]
    public string? ImageUrl { get; set; }

    [MaxLength(500, ErrorMessage = "El enlace externo no puede exceder los 500 caracteres.")]
    public string? ExternalUrl { get; set; }

    [MaxLength(50, ErrorMessage = "La categoría no puede exceder los 50 caracteres.")]
    public string? Category { get; set; } // Ej: "Aviso", "Institucional", "Transporte", "Eventos"

    public bool IsImportant { get; set; } = false;

    /// <summary>
    /// ID de la universidad a la que pertenece la noticia. Si es nulo, se asocia automáticamente a la universidad del administrador o se considera global.
    /// </summary>
    public Guid? UniversityId { get; set; }
}

/// <summary>
/// DTO para actualizar una noticia existente (Admin/UPT).
/// </summary>
public class UpdateNewsDto
{
    [Required(ErrorMessage = "El título es obligatorio.")]
    [MaxLength(200, ErrorMessage = "El título no puede exceder los 200 caracteres.")]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "El resumen no puede exceder los 500 caracteres.")]
    public string? Summary { get; set; }

    [Required(ErrorMessage = "El contenido de la noticia es obligatorio.")]
    public string Content { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "La URL de la imagen no puede exceder los 500 caracteres.")]
    public string? ImageUrl { get; set; }

    [MaxLength(500, ErrorMessage = "El enlace externo no puede exceder los 500 caracteres.")]
    public string? ExternalUrl { get; set; }

    [MaxLength(50, ErrorMessage = "La categoría no puede exceder los 50 caracteres.")]
    public string? Category { get; set; }

    public bool IsImportant { get; set; } = false;

    public bool IsActive { get; set; } = true;

    public Guid? UniversityId { get; set; }
}

/// <summary>
/// DTO de filtros para consultar noticias con paginación.
/// </summary>
public class NewsFilterDto
{
    public string? SearchTerm { get; set; }
    public Guid? UniversityId { get; set; }
    public string? Category { get; set; }
    public bool? IsImportant { get; set; }
    public bool? IsActive { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
