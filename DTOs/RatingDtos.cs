using CarpoolApi.Models;

namespace CarpoolApi.DTOs;

/// <summary>
/// DTO enviado por un pasajero para calificar al conductor de un viaje.
/// </summary>
public class CreateDriverRatingDto
{
    public Guid RideId { get; set; }
    
    /// <summary>
    /// Puntuación (1 = Bad, 2 = Neutral, 3 = Good). Por defecto Neutral (2).
    /// </summary>
    public RideRatingScore Score { get; set; } = RideRatingScore.Neutral;
    
    public string? Comment { get; set; }
}

/// <summary>
/// DTO de calificación individual para un pasajero específico.
/// </summary>
public class PassengerRatingItemDto
{
    public Guid TargetUserId { get; set; }
    
    /// <summary>
    /// Puntuación (1 = Bad, 2 = Neutral, 3 = Good). Por defecto Neutral (2).
    /// </summary>
    public RideRatingScore Score { get; set; } = RideRatingScore.Neutral;
    
    public string? Comment { get; set; }
}

/// <summary>
/// DTO enviado por el conductor para calificar a sus pasajeros en un viaje.
/// </summary>
public class CreateBatchPassengerRatingsDto
{
    public Guid RideId { get; set; }
    public List<PassengerRatingItemDto> Ratings { get; set; } = new List<PassengerRatingItemDto>();
}

/// <summary>
/// Resumen de la reputación y puntuación de un usuario / conductor.
/// </summary>
public class UserRatingSummaryDto
{
    public Guid UserId { get; set; }
    public double AverageScore { get; set; }
    public int TotalRatingsReceived { get; set; }
    public string ReputationStatus { get; set; } = string.Empty; // "Excelente", "Regular", "Mala Puntuación"
    public int SearchDelaySeconds { get; set; }
}
