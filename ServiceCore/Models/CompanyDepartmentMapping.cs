using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models;

public class CompanyDepartmentMapping
{
    public int Id { get; set; }
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public int? CompanyId { get; set; }
    public Company? Company { get; set; }
    public int? SuggestedCompanyId { get; set; }
    public Company? SuggestedCompany { get; set; }
    [Required, StringLength(30)] public string MappingStatus { get; set; } = "Unassigned";
    [StringLength(20)] public string Confidence { get; set; } = "None";
    public DateTime? ReviewedAt { get; set; }
    public int? ReviewedByUserId { get; set; }
    public User? ReviewedByUser { get; set; }
}
