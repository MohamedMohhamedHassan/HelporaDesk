using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models;

public class Company
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Code { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
