using System.ComponentModel.DataAnnotations;

namespace CarpoolApi.DTOs;

/// <summary>
/// DTO con la información de un bus universitario de la UPT para estudiantes y conductores.
/// </summary>
public class UniversityBusDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? RouteName { get; set; } // "Ruta A", "Ruta B"
    public string? RouteDestination { get; set; } // "Cono Sur", "Cono Norte / Centro"
    public bool IsSharingLocation { get; set; }
    public double? CurrentLatitude { get; set; }
    public double? CurrentLongitude { get; set; }
    public DateTime? LastLocationUpdate { get; set; }
    public string? RouteNotes { get; set; }
    public string? ScheduleNotes { get; set; }
    public Guid? UserId { get; set; }
    public string? DriverName { get; set; }
    public string? DriverPhoneNumber { get; set; }
}

/// <summary>
/// DTO para crear un bus universitario (Admin).
/// </summary>
public class CreateUniversityBusDto
{
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty; // Ej: "Bus 01"

    [MaxLength(50)]
    public string? RouteName { get; set; } // Ej: "Ruta A"

    [MaxLength(100)]
    public string? RouteDestination { get; set; } // Ej: "Cono Sur"

    [MaxLength(255)]
    public string? RouteNotes { get; set; } // Ej: "Bajadas: Grifo Manuel A. Odría, Av. Leguía, Óvalo Tarapacá"

    [MaxLength(255)]
    public string? ScheduleNotes { get; set; } // Ej: "Turno Noche: 3 vueltas desde las 8:00 PM"
}

/// <summary>
/// DTO para editar los datos o notas de un bus universitario (Admin).
/// </summary>
public class UpdateUniversityBusDto
{
    [MaxLength(50)]
    public string? Name { get; set; }

    [MaxLength(50)]
    public string? RouteName { get; set; } // Ej: "Ruta A"

    [MaxLength(100)]
    public string? RouteDestination { get; set; } // Ej: "Cono Sur"

    [MaxLength(255)]
    public string? RouteNotes { get; set; }

    [MaxLength(255)]
    public string? ScheduleNotes { get; set; }
}

/// <summary>
/// DTO opcional para cuando el chofer inicia la transmisión de ubicación y desea confirmar o cambiar la ruta que tomará.
/// </summary>
public class StartSharingBusLocationDto
{
    [MaxLength(50)]
    public string? RouteName { get; set; } // "Ruta A", "Ruta B"

    [MaxLength(100)]
    public string? RouteDestination { get; set; }
}

/// <summary>
/// DTO para que el chofer envíe las coordenadas GPS en vivo de su bus.
/// </summary>
public class UpdateBusLocationDto
{
    [Required]
    public double Latitude { get; set; }

    [Required]
    public double Longitude { get; set; }

    public double? Heading { get; set; }
    public double? Speed { get; set; }
}

/// <summary>
/// DTO para que un administrador asigne o modifique roles a un usuario (Admin, BusDriver, Driver).
/// </summary>
public class UpdateUserRolesDto
{
    public bool? IsAdmin { get; set; }
    public bool? IsBusDriver { get; set; }
    public bool? IsDriver { get; set; }
}
