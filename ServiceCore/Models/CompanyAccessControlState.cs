namespace ServiceCore.Models;

public class CompanyAccessControlState
{
    public int Id { get; set; }
    public bool IsEnforcementEnabled { get; set; }
    public int? ActivatedByUserId { get; set; }
    public User? ActivatedByUser { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? LastValidatedAt { get; set; }
    public string? LastValidationSummary { get; set; }
}
