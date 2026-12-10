using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models;

public class UserCompanyMembership
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public bool IsPrimary { get; set; }
    public bool IsApproved { get; set; }
    [Required, StringLength(30)] public string MappingStatus { get; set; } = "Unassigned";
    [StringLength(20)] public string Confidence { get; set; } = "None";
    public DateTime? ReviewedAt { get; set; }
    public int? ReviewedByUserId { get; set; }
    public User? ReviewedByUser { get; set; }
}
