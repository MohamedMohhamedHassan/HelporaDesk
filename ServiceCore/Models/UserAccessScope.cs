using System.ComponentModel.DataAnnotations;
namespace ServiceCore.Models;
public class UserAccessScope
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    [Required, StringLength(50)] public string Module { get; set; } = string.Empty;
    public int LocationId { get; set; }
    public Location Location { get; set; } = null!;
    [Required, StringLength(100)] public string Department { get; set; } = string.Empty;
}
