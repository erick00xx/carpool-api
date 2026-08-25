using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarpoolApi.Models;

public class RideRating : BaseEntity
{
    public Guid RideId { get; set; }
    public Guid EvaluatorUserId { get; set; }
    public Guid TargetUserId { get; set; }

    public RideRatingScore Score { get; set; } = RideRatingScore.Neutral;

    [MaxLength(500)]
    public string? Comment { get; set; }

    [ForeignKey(nameof(RideId))]
    public Ride Ride { get; set; } = null!;

    [ForeignKey(nameof(EvaluatorUserId))]
    public User EvaluatorUser { get; set; } = null!;

    [ForeignKey(nameof(TargetUserId))]
    public User TargetUser { get; set; } = null!;
}
