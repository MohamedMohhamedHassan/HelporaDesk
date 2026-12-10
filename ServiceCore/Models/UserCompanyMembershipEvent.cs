using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models;

/// <summary>
/// Immutable membership decision. This is an event, not a current-state row.
/// Existing UserCompanyMembership rows remain the legacy baseline and are never edited by this model.
/// </summary>
public class UserCompanyMembershipEvent
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    [Required, StringLength(20)]
    public string EventType { get; set; } = "Granted";

    public bool IsPrimary { get; set; }
    public bool IsApproved { get; set; }

    [Required, StringLength(30)]
    public string MappingStatus { get; set; } = "Assigned";

    [StringLength(20)]
    public string Confidence { get; set; } = "Approved";

    [StringLength(500)]
    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;
    public int? ActorUserId { get; set; }
    public User? ActorUser { get; set; }

    [StringLength(100)]
    public string? IpAddress { get; set; }
}
