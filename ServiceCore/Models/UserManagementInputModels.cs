using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models;

/// <summary>Fields accepted when creating a user. This is intentionally not the User entity.</summary>
public class UserCreateInputModel
{
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [StringLength(100)]
    public string? AdUsername { get; set; }

    [StringLength(50)]
    public string? Role { get; set; }

    [StringLength(100)]
    public string? Department { get; set; }

    [StringLength(150)]
    public string? Position { get; set; }

    [StringLength(50)]
    public string? PhoneNumber { get; set; }

    public int? LocationId { get; set; }
    public int? ReportsToId { get; set; }
    public int? ApprovalManagerId { get; set; }

    [DataType(DataType.Password)]
    public string? InitialPassword { get; set; }
}

public sealed class UserEditInputModel : UserCreateInputModel
{
    [Required]
    public int Id { get; set; }
}

public sealed class UserPasswordResetInputModel
{
    [Required]
    public int Id { get; set; }

    [Required, MinLength(12), DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;
}
