namespace CarpoolApi.DTOs;

public class StopPointFilterDto
{
    public string? SearchTerm { get; set; }
    public Guid? UniversityId { get; set; }
    public bool? IsActive { get; set; }
    public bool? IsPickupPoint { get; set; }
    public bool? IsDropoffPoint { get; set; }

    public string? SortBy { get; set; } = "Name";
    public bool SortDescending { get; set; } = false;
}
