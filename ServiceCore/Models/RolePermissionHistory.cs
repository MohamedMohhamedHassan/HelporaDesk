using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models;

/// <summary>
/// Immutable role-permission decision. Existing RolePermission rows remain the legacy baseline.
/// </summary>
public class RolePermissionHistory
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string RoleName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string FeatureKey { get; set; } = string.Empty;

    public bool IsAllowed { get; set; }

    [Required, StringLength(20)]
    public string ChangeType { get; set; } = "Granted";

    [StringLength(500)]
    public string? Reason { get; set; }

    public int? ActorUserId { get; set; }
    public User? ActorUser { get; set; }
    public DateTime CreatedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;

    [StringLength(100)]
    public string? IpAddress { get; set; }
}
