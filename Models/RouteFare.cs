using System.ComponentModel.DataAnnotations.Schema;

namespace CarpoolApi.Models;

public class RouteFare : BaseEntity
{
    public Guid OriginStopPointId { get; set; }
    public Guid DestinationStopPointId { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    [ForeignKey(nameof(OriginStopPointId))]
    public StopPoint OriginStopPoint { get; set; } = null!;

    [ForeignKey(nameof(DestinationStopPointId))]
    public StopPoint DestinationStopPoint { get; set; } = null!;
}
