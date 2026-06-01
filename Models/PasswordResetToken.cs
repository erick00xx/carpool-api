using System.ComponentModel.DataAnnotations.Schema;

namespace CarpoolApi.Models;

public class PasswordResetToken : BaseEntity
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public string? RequestIp { get; set; }

    [ForeignKey("UserId")]
    public User? User { get; set; }
}
