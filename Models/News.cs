using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarpoolApi.Models;

public class News : BaseEntity
{
    public Guid? UniversityId { get; set; }

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Summary { get; set; }

    public string Content { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    [MaxLength(500)]
    public string? ExternalUrl { get; set; }

    [MaxLength(50)]
    public string? Category { get; set; } // Ej: "Aviso", "Institucional", "Transporte", "Eventos"

    public bool IsImportant { get; set; } = false; // Permite destacar o fijar en la cabecera/carrusel de la app

    public bool IsActive { get; set; } = true; // Control de publicación y borrado lógico

    // Relaciones
    [ForeignKey(nameof(UniversityId))]
    public University? University { get; set; }
}
