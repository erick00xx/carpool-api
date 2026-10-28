using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarpoolApi.Models;

public class UniversityBus : BaseEntity
{
    public Guid UniversityId { get; set; }

    [MaxLength(50)]
    public string Name { get; set; } = string.Empty; // "Bus 01", "Bus 02"

    // Chofer que está manejando el bus en este momento (dinámico, no fijo para siempre)
    public Guid? UserId { get; set; }

    // Estado real: Si está transmitiendo = está trabajando en ruta
    public bool IsSharingLocation { get; set; } = false;

    // Coordenadas GPS actuales
    public double? CurrentLatitude { get; set; }
    public double? CurrentLongitude { get; set; }
    public DateTime? LastLocationUpdate { get; set; }

    // Información de la ruta asignada (ej: "Ruta A", "Ruta B")
    [MaxLength(50)]
    public string? RouteName { get; set; } // "Ruta A", "Ruta B"

    [MaxLength(100)]
    public string? RouteDestination { get; set; } // Ej: "Cono Sur", "Cono Norte / Centro"

    // Información informativa para los alumnos (bajadas en el camino, paraderos de descenso)
    [MaxLength(255)]
    public string? RouteNotes { get; set; } // Ej: "Bajadas: Grifo Manuel A. Odría, Av. Leguía, Óvalo Tarapacá"

    [MaxLength(255)]
    public string? ScheduleNotes { get; set; } // Ej: "Turno Noche: 3 vueltas desde las 8:00 PM"

    public bool IsActive { get; set; } = true;

    // Relaciones
    [ForeignKey(nameof(UniversityId))]
    public University University { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }
}
