using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models
{
    public class RolePermission
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string RoleName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string FeatureKey { get; set; } = string.Empty;

        public bool IsAllowed { get; set; } = true;

        public int? RoleId { get; set; }
        public Role? Role { get; set; }

        public int? PermissionId { get; set; }
        public Permission? Permission { get; set; }

        public bool IsActiveDirectoryInherited { get; set; }

        [StringLength(500)]
        public string? Source { get; set; }
    }
}
