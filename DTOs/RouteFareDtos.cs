namespace CarpoolApi.DTOs;

public class RouteFareResponseDto
{
    public Guid Id { get; set; }
    public Guid OriginStopPointId { get; set; }
    public string OriginStopPointName { get; set; } = string.Empty;
    public Guid DestinationStopPointId { get; set; }
    public string DestinationStopPointName { get; set; } = string.Empty;
    public decimal Price { get; set; }
}

public class MissingRouteFareDto
{
    public Guid OriginStopPointId { get; set; }
    public string OriginStopPointName { get; set; } = string.Empty;
    public Guid DestinationStopPointId { get; set; }
    public string DestinationStopPointName { get; set; } = string.Empty;
}

public class SaveRouteFareDto
{
    public Guid OriginStopPointId { get; set; }
    public Guid DestinationStopPointId { get; set; }
    public decimal Price { get; set; }
}
