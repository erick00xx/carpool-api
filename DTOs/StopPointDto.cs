namespace CarpoolApi.DTOs;

public class StopPointCreateDto
{
    public Guid? UniversityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; }
    public string Address { get; set; } = string.Empty;
    public bool IsPickupPoint { get; set; }
    public bool IsDropoffPoint { get; set; }
}

public class StopPointUpdateDto
{
    public Guid? UniversityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; }
    public string Address { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsPickupPoint { get; set; }
    public bool IsDropoffPoint { get; set; }
}

public class StopPointsDto
{
    public Guid Id { get; set; }
    public Guid? UniversityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; }
    public string Address { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsPickupPoint { get; set; }
    public bool IsDropoffPoint { get; set; }
}