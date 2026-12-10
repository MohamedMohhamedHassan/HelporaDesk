using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models;

/// <summary>
/// Immutable project/company mapping decision. The legacy Project.CompanyId is retained as a baseline.
/// </summary>
public class ProjectCompanyMappingHistory
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public int? CompanyId { get; set; }
    public Company? Company { get; set; }
    public int? PreviousCompanyId { get; set; }
    public Company? PreviousCompany { get; set; }

    [Required, StringLength(30)]
    public string MappingStatus { get; set; } = "Unassigned";

    [StringLength(20)]
    public string Confidence { get; set; } = "None";

    [StringLength(500)]
    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;
    public int? ActorUserId { get; set; }
    public User? ActorUser { get; set; }

    [StringLength(100)]
    public string? IpAddress { get; set; }
}
