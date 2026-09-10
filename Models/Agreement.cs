using System.ComponentModel.DataAnnotations;

namespace CarpoolApi.Models;

public class Agreement : BaseEntity
{
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Driver> Drivers { get; set; } = new List<Driver>();
}
