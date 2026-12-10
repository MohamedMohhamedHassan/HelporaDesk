using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models;

public class CompanyMappingAudit
{
    public int Id { get; set; }
    [Required, StringLength(50)] public string EntityType { get; set; } = string.Empty;
    [Required, StringLength(100)] public string EntityId { get; set; } = string.Empty;
    public int? CompanyId { get; set; }
    public Company? Company { get; set; }
    [Required, StringLength(50)] public string Action { get; set; } = string.Empty;
    public string? PreviousValue { get; set; }
    public string? NewValue { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    [StringLength(100)] public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;
}
