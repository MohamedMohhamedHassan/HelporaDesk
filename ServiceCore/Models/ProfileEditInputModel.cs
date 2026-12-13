using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models;

public sealed class ProfileEditInputModel
{
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(50)]
    public string? PhoneNumber { get; set; }

    [StringLength(100)]
    public string? Department { get; set; }
}
