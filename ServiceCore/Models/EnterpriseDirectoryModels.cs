using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models
{
    public class ActiveDirectoryUser
    {
        public int Id { get; set; }

        [Required, StringLength(150)]
        public string SamAccountName { get; set; } = string.Empty;

        [StringLength(250)]
        public string? UserPrincipalName { get; set; }

        [StringLength(250)]
        public string? DisplayName { get; set; }

        [StringLength(250), EmailAddress]
        public string? Email { get; set; }

        [StringLength(150)]
        public string? Department { get; set; }

        [StringLength(150)]
        public string? JobTitle { get; set; }

        [StringLength(500)]
        public string? ManagerDn { get; set; }

        [StringLength(150)]
        public string? OfficeLocation { get; set; }

        [Required, StringLength(1000)]
        public string DistinguishedName { get; set; } = string.Empty;

        [Required, StringLength(64)]
        public string ObjectGuid { get; set; } = string.Empty;

        [StringLength(256)]
        public string? ObjectSid { get; set; }

        public bool IsEnabled { get; set; }
        public DateTime LastSyncedAt { get; set; } = DateTime.UtcNow;

        public ICollection<ActiveDirectoryUserGroup> Groups { get; set; } = new List<ActiveDirectoryUserGroup>();
    }

    public class ActiveDirectoryGroup
    {
        public int Id { get; set; }

        [Required, StringLength(250)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string SamAccountName { get; set; } = string.Empty;

        [Required, StringLength(1000)]
        public string DistinguishedName { get; set; } = string.Empty;

        [Required, StringLength(64)]
        public string ObjectGuid { get; set; } = string.Empty;

        [StringLength(256)]
        public string? ObjectSid { get; set; }

        [StringLength(100)]
        public string? GroupType { get; set; }

        [StringLength(1000)]
        public string? Description { get; set; }

        public DateTime LastSyncedAt { get; set; } = DateTime.UtcNow;

        public ICollection<ActiveDirectoryUserGroup> Users { get; set; } = new List<ActiveDirectoryUserGroup>();
        public ICollection<PolicyMapping> PolicyMappings { get; set; } = new List<PolicyMapping>();
    }

    public class ActiveDirectoryOrganizationalUnit
    {
        public int Id { get; set; }

        [Required, StringLength(250)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(1000)]
        public string DistinguishedName { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? ParentDistinguishedName { get; set; }

        [Required, StringLength(64)]
        public string ObjectGuid { get; set; } = string.Empty;

        public string? LinkedGroupPolicyIds { get; set; }
        public DateTime LastSyncedAt { get; set; } = DateTime.UtcNow;
    }

    public class ActiveDirectoryUserGroup
    {
        public int Id { get; set; }
        public int ActiveDirectoryUserId { get; set; }
        public ActiveDirectoryUser ActiveDirectoryUser { get; set; } = null!;
        public int ActiveDirectoryGroupId { get; set; }
        public ActiveDirectoryGroup ActiveDirectoryGroup { get; set; } = null!;
        public bool IsDirect { get; set; } = true;

        [StringLength(1000)]
        public string? SourceDn { get; set; }

        public DateTime LastSyncedAt { get; set; } = DateTime.UtcNow;
    }

    public class GroupPolicy
    {
        public int Id { get; set; }

        [Required, StringLength(250)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(64)]
        public string Guid { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? DistinguishedName { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Enabled";

        [StringLength(1000)]
        public string? LinkedOuDn { get; set; }

        public string? SecurityFiltering { get; set; }
        public string? WmiFilter { get; set; }
        public DateTime? LastModifiedAt { get; set; }

        [StringLength(250)]
        public string? ModifiedBy { get; set; }

        public bool IsEnabled { get; set; } = true;
        public DateTime LastSyncedAt { get; set; } = DateTime.UtcNow;

        public ICollection<PolicyMapping> PolicyMappings { get; set; } = new List<PolicyMapping>();
    }

    public class Permission
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Module { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string Action { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string Key { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class UserRole
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public int RoleId { get; set; }
        public Role Role { get; set; } = null!;
        public bool IsActiveDirectoryInherited { get; set; }

        [StringLength(256)]
        public string? SourceAdGroupSid { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class PolicyMapping
    {
        public int Id { get; set; }
        public int? GroupPolicyId { get; set; }
        public GroupPolicy? GroupPolicy { get; set; }
        public int? ActiveDirectoryGroupId { get; set; }
        public ActiveDirectoryGroup? ActiveDirectoryGroup { get; set; }

        [Required, StringLength(100)]
        public string ApplicationModule { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string PermissionAction { get; set; } = string.Empty;

        public bool IsEnabled { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class EffectivePermissionSnapshot
    {
        public int Id { get; set; }
        public int? UserId { get; set; }
        public User? User { get; set; }

        [Required, StringLength(150)]
        public string UserKey { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Module { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string Action { get; set; } = string.Empty;

        public bool IsAllowed { get; set; }

        [Required, StringLength(50)]
        public string Source { get; set; } = "None";

        [StringLength(500)]
        public string? SourceName { get; set; }

        public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
    }

    public class SyncJob
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Type { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string Status { get; set; } = "Queued";

        public DateTime StartedAt { get; set; } = DateTime.UtcNow;
        public DateTime? FinishedAt { get; set; }
        public int UsersSynced { get; set; }
        public int GroupsSynced { get; set; }
        public int OusSynced { get; set; }
        public int GposSynced { get; set; }
        public int MembershipsSynced { get; set; }
        public int MappingsGenerated { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class AuditLog
    {
        public int Id { get; set; }

        [StringLength(250)]
        public string? Actor { get; set; }

        [Required, StringLength(100)]
        public string Action { get; set; } = string.Empty;

        [StringLength(100)]
        public string? EntityType { get; set; }

        [StringLength(100)]
        public string? EntityId { get; set; }

        public string? OldValue { get; set; }
        public string? NewValue { get; set; }

        [StringLength(100)]
        public string? IpAddress { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class ActiveDirectoryAuditEvent
    {
        public int Id { get; set; }

        public long EventRecordId { get; set; }

        public int EventId { get; set; }

        [Required, StringLength(100)]
        public string DomainController { get; set; } = string.Empty;

        [Required, StringLength(80)]
        public string Category { get; set; } = string.Empty;

        [StringLength(30)]
        public string Severity { get; set; } = "Info";

        [StringLength(250)]
        public string? Actor { get; set; }

        [StringLength(250)]
        public string? TargetAccount { get; set; }

        [StringLength(100)]
        public string? SourceIpAddress { get; set; }

        [StringLength(100)]
        public string? WorkstationName { get; set; }

        [StringLength(100)]
        public string? LogonType { get; set; }

        [StringLength(250)]
        public string? ObjectName { get; set; }

        public string? Message { get; set; }

        public string? RawPropertiesJson { get; set; }

        public DateTime EventTimeUtc { get; set; }
        public DateTime CollectedAt { get; set; } = DateTime.UtcNow;
    }
}
