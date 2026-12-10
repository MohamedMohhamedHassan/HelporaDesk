using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models;

/// <summary>
/// Immutable department/company mapping decision. A null CompanyId explicitly records an unassigned decision.
/// </summary>
public class CompanyDepartmentMappingHistory
{
    public int Id { get; set; }
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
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
