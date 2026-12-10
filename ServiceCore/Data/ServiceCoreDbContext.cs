using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Models;

namespace ServiceCore.Data
{
    public class ServiceCoreDbContext : DbContext, IDataProtectionKeyContext
    {
        public ServiceCoreDbContext(DbContextOptions<ServiceCoreDbContext> options) : base(options)
        {
        }

        public DbSet<Ticket> Tickets { get; set; } = null!;
        public DbSet<TicketLink> TicketLinks { get; set; } = null!;

        // DataProtection keys stored in SQL — survives restarts, deployments, failovers
        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;
        public DbSet<Problem> Problems { get; set; } = null!;
        public DbSet<ProblemIncident> ProblemIncidents { get; set; } = null!;
        public DbSet<ProblemActivity> ProblemActivities { get; set; } = null!;
        public DbSet<Project> Projects { get; set; } = null!;
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<RolePermission> RolePermissions { get; set; } = null!;
        public DbSet<Permission> Permissions { get; set; } = null!;
        public DbSet<UserRole> UserRoles { get; set; } = null!;
        public DbSet<UserAccessScope> UserAccessScopes { get; set; } = null!;
        public DbSet<Company> Companies { get; set; } = null!;
        public DbSet<CompanyDepartmentMapping> CompanyDepartmentMappings { get; set; } = null!;
        public DbSet<CompanyLocationMapping> CompanyLocationMappings { get; set; } = null!;
        public DbSet<UserCompanyMembership> UserCompanyMemberships { get; set; } = null!;
        public DbSet<UserCompanyMembershipEvent> UserCompanyMembershipEvents { get; set; } = null!;
        public DbSet<CompanyDepartmentMappingHistory> CompanyDepartmentMappingHistory { get; set; } = null!;
        public DbSet<CompanyLocationMappingHistory> CompanyLocationMappingHistory { get; set; } = null!;
        public DbSet<ProjectCompanyMappingHistory> ProjectCompanyMappingHistory { get; set; } = null!;
        public DbSet<CompanyMappingAudit> CompanyMappingAudits { get; set; } = null!;
        public DbSet<CompanyAccessControlState> CompanyAccessControlStates { get; set; } = null!;
        public DbSet<RolePermissionHistory> RolePermissionHistory { get; set; } = null!;
        public DbSet<UserLoginAttempt> UserLoginAttempts { get; set; } = null!;
        public DbSet<UserMfaOtp> UserMfaOtps { get; set; } = null!;
        public DbSet<KanbanCard> KanbanCards { get; set; } = null!;
        public DbSet<Article> Articles { get; set; } = null!;
        public DbSet<Department> Departments { get; set; } = null!;
        public DbSet<AssetCategory> AssetCategories { get; set; } = null!;
        public DbSet<AssetAssignment> AssetAssignments { get; set; } = null!;
        public DbSet<AssetMaintenance> AssetMaintenances { get; set; } = null!;
        public DbSet<AssetHistory> AssetHistories { get; set; } = null!;
        public DbSet<Approval> Approvals { get; set; } = null!;
        public DbSet<Role> Roles { get; set; } = null!;

        public DbSet<TicketCategory> TicketCategories { get; set; } = null!;
        public DbSet<TicketPriority> TicketPriorities { get; set; } = null!;
        public DbSet<TicketStatus> TicketStatuses { get; set; } = null!;
        public DbSet<TicketComment> TicketComments { get; set; } = null!;
        public DbSet<TicketAttachment> TicketAttachments { get; set; } = null!;
        public DbSet<ServiceCore.Models.Asset> Assets { get; set; } = null!;
        public DbSet<ServiceCore.Models.Setting> Settings { get; set; } = null!;
        public DbSet<Location> Locations { get; set; } = null!;
        public DbSet<AssetStatus> AssetStatuses { get; set; } = null!;

        public DbSet<ProjectTask> ProjectTasks { get; set; } = null!;
        public DbSet<Milestone> Milestones { get; set; } = null!;
        public DbSet<Comment> Comments { get; set; } = null!;
        public DbSet<ActivityLog> ActivityLogs { get; set; } = null!;
        public DbSet<Attachment> Attachments { get; set; } = null!;
        public DbSet<TaskUploadSession> TaskUploadSessions { get; set; } = null!;
        public DbSet<Notification> Notifications { get; set; } = null!;
        public DbSet<HelpChatConversation> HelpChatConversations { get; set; } = null!;
        public DbSet<HelpChatMessage> HelpChatMessages { get; set; } = null!;
        public DbSet<HelpChatAttachment> HelpChatAttachments { get; set; } = null!;

        // Solutions Module
        public DbSet<Solution> Solutions { get; set; } = null!;
        public DbSet<SolutionTopic> SolutionTopics { get; set; } = null!;
        public DbSet<SolutionAttachment> SolutionAttachments { get; set; } = null!;

        // Contract Management Module
        public DbSet<Vendor> Vendors { get; set; } = null!;
        public DbSet<ContractType> ContractTypes { get; set; } = null!;
        public DbSet<Contract> Contracts { get; set; } = null!;
        public DbSet<ContractAttachment> ContractAttachments { get; set; } = null!;
        public DbSet<ContractApproval> ContractApprovals { get; set; } = null!;
        public DbSet<ContractPayment> ContractPayments { get; set; } = null!;
        public DbSet<ContractRenewal> ContractRenewals { get; set; } = null!;
        public DbSet<ContractExtraLimit> ContractExtraLimits { get; set; } = null!;
        public DbSet<ContractHistory> ContractHistories { get; set; } = null!;

        // Change Management Module
        public DbSet<ChangeRequest> ChangeRequests { get; set; } = null!;
        public DbSet<ChangeApproval> ChangeApprovals { get; set; } = null!;
        public DbSet<ChangeTask> ChangeTasks { get; set; } = null!;
        public DbSet<ChangeActivity> ChangeActivities { get; set; } = null!;
        public DbSet<ChangeAsset> ChangeAssets { get; set; } = null!;

        // AI Studio
        public DbSet<AiStudioSession> AiStudioSessions { get; set; } = null!;
        public DbSet<AiStudioMessage> AiStudioMessages { get; set; } = null!;

        // Monitoring Module
        public DbSet<MonitoringAgent> MonitoringAgents { get; set; } = null!;
        public DbSet<MonitoringLog> MonitoringLogs { get; set; } = null!;

        // Enterprise AD/GPO Permission Sync
        public DbSet<ActiveDirectoryUser> ActiveDirectoryUsers { get; set; } = null!;
        public DbSet<ActiveDirectoryGroup> ActiveDirectoryGroups { get; set; } = null!;
        public DbSet<ActiveDirectoryOrganizationalUnit> ActiveDirectoryOrganizationalUnits { get; set; } = null!;
        public DbSet<ActiveDirectoryUserGroup> ActiveDirectoryUserGroups { get; set; } = null!;
        public DbSet<GroupPolicy> GroupPolicies { get; set; } = null!;
        public DbSet<PolicyMapping> PolicyMappings { get; set; } = null!;
        public DbSet<EffectivePermissionSnapshot> EffectivePermissionSnapshots { get; set; } = null!;
        public DbSet<SyncJob> SyncJobs { get; set; } = null!;
        public DbSet<AuditLog> AuditLogs { get; set; } = null!;
        public DbSet<ActiveDirectoryAuditEvent> ActiveDirectoryAuditEvents { get; set; } = null!;

        // Migrated from EnterpriseAdManager
        public DbSet<AdComputer> AdComputers { get; set; } = null!;
        public DbSet<AdOrganizationalUnit> AdOrganizationalUnits { get; set; } = null!;
        public DbSet<AdGroupPolicyObject> AdGroupPolicyObjects { get; set; } = null!;
        public DbSet<AdGpoLink> AdGpoLinks { get; set; } = null!;
        public DbSet<OpenVacancy> OpenVacancies { get; set; } = null!;
        public DbSet<VacancyApplication> VacancyApplications { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>()
                .HasOne(u => u.ReportsTo)
                .WithMany()
                .HasForeignKey(u => u.ReportsToId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Permission>()
                .HasIndex(p => p.Key)
                .IsUnique();

            modelBuilder.Entity<Role>()
                .HasIndex(r => r.Name)
                .IsUnique();

            modelBuilder.Entity<UserRole>()
                .HasIndex(ur => new { ur.UserId, ur.RoleId })
                .IsUnique();

            modelBuilder.Entity<UserAccessScope>()
                .HasIndex(s => new { s.UserId, s.Module, s.LocationId, s.Department })
                .IsUnique();
            modelBuilder.Entity<UserAccessScope>()
                .HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<UserAccessScope>()
                .HasOne(s => s.Location).WithMany().HasForeignKey(s => s.LocationId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Company>()
                .HasIndex(c => c.Code).IsUnique();

            modelBuilder.Entity<CompanyDepartmentMapping>()
                .HasIndex(m => m.DepartmentId).IsUnique();
            modelBuilder.Entity<CompanyDepartmentMapping>()
                .HasOne(m => m.Department).WithMany().HasForeignKey(m => m.DepartmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CompanyDepartmentMapping>()
                .HasOne(m => m.Company).WithMany().HasForeignKey(m => m.CompanyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CompanyDepartmentMapping>()
                .HasOne(m => m.SuggestedCompany).WithMany().HasForeignKey(m => m.SuggestedCompanyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CompanyDepartmentMapping>()
                .HasOne(m => m.ReviewedByUser).WithMany().HasForeignKey(m => m.ReviewedByUserId).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<CompanyLocationMapping>()
                .HasIndex(m => m.LocationId).IsUnique();
            modelBuilder.Entity<CompanyLocationMapping>()
                .HasOne(m => m.Location).WithMany().HasForeignKey(m => m.LocationId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CompanyLocationMapping>()
                .HasOne(m => m.Company).WithMany().HasForeignKey(m => m.CompanyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CompanyLocationMapping>()
                .HasOne(m => m.SuggestedCompany).WithMany().HasForeignKey(m => m.SuggestedCompanyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CompanyLocationMapping>()
                .HasOne(m => m.ReviewedByUser).WithMany().HasForeignKey(m => m.ReviewedByUserId).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<UserCompanyMembership>()
                .HasIndex(m => new { m.UserId, m.CompanyId }).IsUnique();
            modelBuilder.Entity<UserCompanyMembership>()
                .HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<UserCompanyMembership>()
                .HasOne(m => m.Company).WithMany().HasForeignKey(m => m.CompanyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<UserCompanyMembership>()
                .HasOne(m => m.ReviewedByUser).WithMany().HasForeignKey(m => m.ReviewedByUserId).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<UserCompanyMembershipEvent>()
                .HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<UserCompanyMembershipEvent>()
                .HasOne(e => e.Company).WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<UserCompanyMembershipEvent>()
                .HasOne(e => e.ActorUser).WithMany().HasForeignKey(e => e.ActorUserId).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<CompanyDepartmentMappingHistory>()
                .HasOne(h => h.Department).WithMany().HasForeignKey(h => h.DepartmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CompanyDepartmentMappingHistory>()
                .HasOne(h => h.Company).WithMany().HasForeignKey(h => h.CompanyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CompanyDepartmentMappingHistory>()
                .HasOne(h => h.PreviousCompany).WithMany().HasForeignKey(h => h.PreviousCompanyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CompanyDepartmentMappingHistory>()
                .HasOne(h => h.ActorUser).WithMany().HasForeignKey(h => h.ActorUserId).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<CompanyLocationMappingHistory>()
                .HasOne(h => h.Location).WithMany().HasForeignKey(h => h.LocationId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CompanyLocationMappingHistory>()
                .HasOne(h => h.Company).WithMany().HasForeignKey(h => h.CompanyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CompanyLocationMappingHistory>()
                .HasOne(h => h.PreviousCompany).WithMany().HasForeignKey(h => h.PreviousCompanyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CompanyLocationMappingHistory>()
                .HasOne(h => h.ActorUser).WithMany().HasForeignKey(h => h.ActorUserId).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ProjectCompanyMappingHistory>()
                .HasOne(h => h.Project).WithMany().HasForeignKey(h => h.ProjectId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ProjectCompanyMappingHistory>()
                .HasOne(h => h.Company).WithMany().HasForeignKey(h => h.CompanyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ProjectCompanyMappingHistory>()
                .HasOne(h => h.PreviousCompany).WithMany().HasForeignKey(h => h.PreviousCompanyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ProjectCompanyMappingHistory>()
                .HasOne(h => h.ActorUser).WithMany().HasForeignKey(h => h.ActorUserId).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<CompanyMappingAudit>()
                .HasOne(a => a.Company).WithMany().HasForeignKey(a => a.CompanyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CompanyMappingAudit>()
                .HasOne(a => a.User).WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<CompanyAccessControlState>()
                .HasKey(s => s.Id);
            modelBuilder.Entity<CompanyAccessControlState>()
                .HasOne(s => s.ActivatedByUser).WithMany().HasForeignKey(s => s.ActivatedByUserId).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Project>()
                .HasOne(p => p.Company).WithMany().HasForeignKey(p => p.CompanyId).OnDelete(DeleteBehavior.NoAction);


            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.User)
                .WithMany()
                .HasForeignKey(ur => ur.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(ur => ur.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RolePermission>()
                .HasIndex(rp => new { rp.RoleName, rp.FeatureKey })
                .IsUnique();

            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Role)
                .WithMany()
                .HasForeignKey(rp => rp.RoleId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Permission)
                .WithMany()
                .HasForeignKey(rp => rp.PermissionId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<RolePermissionHistory>()
                .HasOne(h => h.ActorUser).WithMany().HasForeignKey(h => h.ActorUserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<RolePermissionHistory>()
                .HasIndex(h => new { h.RoleName, h.FeatureKey, h.Id });

            modelBuilder.Entity<ActiveDirectoryUser>()
                .HasIndex(u => u.ObjectGuid)
                .IsUnique();

            modelBuilder.Entity<ActiveDirectoryUser>()
                .HasIndex(u => u.SamAccountName);

            modelBuilder.Entity<ActiveDirectoryGroup>()
                .HasIndex(g => g.ObjectGuid)
                .IsUnique();

            modelBuilder.Entity<ActiveDirectoryGroup>()
                .HasIndex(g => g.SamAccountName);

            modelBuilder.Entity<ActiveDirectoryOrganizationalUnit>()
                .HasIndex(ou => ou.ObjectGuid)
                .IsUnique();

            modelBuilder.Entity<ActiveDirectoryUserGroup>()
                .HasIndex(ug => new { ug.ActiveDirectoryUserId, ug.ActiveDirectoryGroupId })
                .IsUnique();

            modelBuilder.Entity<ActiveDirectoryUserGroup>()
                .HasOne(ug => ug.ActiveDirectoryUser)
                .WithMany(u => u.Groups)
                .HasForeignKey(ug => ug.ActiveDirectoryUserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ActiveDirectoryUserGroup>()
                .HasOne(ug => ug.ActiveDirectoryGroup)
                .WithMany(g => g.Users)
                .HasForeignKey(ug => ug.ActiveDirectoryGroupId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<GroupPolicy>()
                .HasIndex(gpo => gpo.Guid)
                .IsUnique();

            modelBuilder.Entity<PolicyMapping>()
                .HasOne(pm => pm.GroupPolicy)
                .WithMany(gp => gp.PolicyMappings)
                .HasForeignKey(pm => pm.GroupPolicyId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<PolicyMapping>()
                .HasOne(pm => pm.ActiveDirectoryGroup)
                .WithMany(g => g.PolicyMappings)
                .HasForeignKey(pm => pm.ActiveDirectoryGroupId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<PolicyMapping>()
                .HasIndex(pm => new { pm.GroupPolicyId, pm.ActiveDirectoryGroupId, pm.ApplicationModule, pm.PermissionAction });

            modelBuilder.Entity<EffectivePermissionSnapshot>()
                .HasIndex(e => new { e.UserKey, e.Module, e.Action });

            modelBuilder.Entity<ActiveDirectoryAuditEvent>()
                .HasIndex(e => new { e.DomainController, e.EventRecordId })
                .IsUnique();

            modelBuilder.Entity<ActiveDirectoryAuditEvent>()
                .HasIndex(e => new { e.EventTimeUtc, e.EventId, e.Category });

            // Project Owner (One-to-Many)
            modelBuilder.Entity<Project>()
                .HasOne(p => p.Owner)
                .WithMany()
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Project Team Lead (One-to-Many)
            modelBuilder.Entity<Project>()
                .HasOne(p => p.TeamLead)
                .WithMany()
                .HasForeignKey(p => p.TeamLeadId)
                .OnDelete(DeleteBehavior.Restrict);

            // Project Creator (One-to-Many)
            modelBuilder.Entity<Project>()
                .HasOne(p => p.Creator)
                .WithMany()
                .HasForeignKey(p => p.CreatorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Project Team Members (Many-to-Many)
            modelBuilder.Entity<Project>()
                .HasMany(p => p.TeamMembers)
                .WithMany(u => u.JoinedProjects)
                .UsingEntity(j => j.ToTable("ProjectTeamMembers"));

            // Project Follow-Up Members
            modelBuilder.Entity<Project>()
                .HasMany(p => p.FollowUpMembers)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "ProjectFollowUpMembers",
                    j => j.HasOne<User>().WithMany().HasForeignKey("FollowUpMembersId").OnDelete(DeleteBehavior.Cascade),
                    j => j.HasOne<Project>().WithMany().HasForeignKey("ProjectId").OnDelete(DeleteBehavior.Cascade)
                );

            // Project Executive Members
            modelBuilder.Entity<Project>()
                .HasMany(p => p.ExecutiveMembers)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "ProjectExecutiveMembers",
                    j => j.HasOne<User>().WithMany().HasForeignKey("ExecutiveMembersId").OnDelete(DeleteBehavior.Cascade),
                    j => j.HasOne<Project>().WithMany().HasForeignKey("ProjectId").OnDelete(DeleteBehavior.Cascade)
                );

            // Project Task Assignees (Many-to-Many)
            modelBuilder.Entity<ProjectTask>()
                .HasMany(t => t.Assignees)
                .WithMany(u => u.AssignedTasks)
                .UsingEntity(j => j.ToTable("TaskAssignees"));

            // Task Follow-Up Members
            modelBuilder.Entity<ProjectTask>()
                .HasMany(t => t.FollowUpMembers)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "TaskFollowUpMembers",
                    j => j.HasOne<User>().WithMany().HasForeignKey("FollowUpMembersId").OnDelete(DeleteBehavior.Cascade),
                    j => j.HasOne<ProjectTask>().WithMany().HasForeignKey("ProjectTaskId").OnDelete(DeleteBehavior.Cascade)
                );

            // Task Executive Members
            modelBuilder.Entity<ProjectTask>()
                .HasMany(t => t.ExecutiveMembers)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "TaskExecutiveMembers",
                    j => j.HasOne<User>().WithMany().HasForeignKey("ExecutiveMembersId").OnDelete(DeleteBehavior.Cascade),
                    j => j.HasOne<ProjectTask>().WithMany().HasForeignKey("ProjectTaskId").OnDelete(DeleteBehavior.Cascade)
                );

            modelBuilder.Entity<ProjectTask>()
                .Property(t => t.RowVersion)
                .IsRowVersion();

            // Legacy AssigneeId (Optional: Restrict delete)
            modelBuilder.Entity<ProjectTask>()
                .HasOne(t => t.Assignee)
                .WithMany()
                .HasForeignKey(t => t.AssigneeId)
                .OnDelete(DeleteBehavior.Restrict);

            // Project Task Creator
            modelBuilder.Entity<ProjectTask>()
                .HasOne(t => t.Creator)
                .WithMany()
                .HasForeignKey(t => t.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Ticket Relationships
            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Requester)
                .WithMany(u => u.SubmittedTickets)
                .HasForeignKey(t => t.RequesterId)
                .OnDelete(DeleteBehavior.SetNull);
            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Assigned)
                .WithMany(u => u.AssignedTickets)
                .HasForeignKey(t => t.AssignedId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Category)
                .WithMany()
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Priority)
                .WithMany()
                .HasForeignKey(t => t.PriorityId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Status)
                .WithMany()
                .HasForeignKey(t => t.StatusId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TicketComment>()
                .HasOne(tc => tc.User)
                .WithMany()
                .HasForeignKey(tc => tc.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Problem>()
                .HasOne(p => p.Asset)
                .WithMany(a => a.Problems)
                .HasForeignKey(p => p.AssetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Asset Financial Properties
            modelBuilder.Entity<ServiceCore.Models.Asset>()
                .Property(a => a.PurchaseCost)
                .HasPrecision(18, 2);

            modelBuilder.Entity<ServiceCore.Models.Asset>()
                .Property(a => a.ResidualValue)
                .HasPrecision(18, 2);

            modelBuilder.Entity<AssetMaintenance>()
                .Property(m => m.Cost)
                .HasPrecision(18, 2);

            // Solution Relationships
            modelBuilder.Entity<Solution>()
                .HasOne(s => s.Topic)
                .WithMany(t => t.Solutions)
                .HasForeignKey(s => s.TopicId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Solution>()
                .HasOne(s => s.Owner)
                .WithMany()
                .HasForeignKey(s => s.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Solution>()
                .HasOne(s => s.Creator)
                .WithMany()
                .HasForeignKey(s => s.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SolutionTopic>()
                .HasOne(t => t.Parent)
                .WithMany(t => t.Children)
                .HasForeignKey(t => t.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            // TicketCategory Hierarchical Relationship
            modelBuilder.Entity<TicketCategory>()
                .HasOne(c => c.Parent)
                .WithMany(c => c.Children)
                .HasForeignKey(c => c.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Contract Module Configuration
            modelBuilder.Entity<Contract>()
                .HasOne(c => c.ContractType)
                .WithMany(t => t.Contracts)
                .HasForeignKey(c => c.ContractTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Contract>()
                .HasOne(c => c.Vendor)
                .WithMany(v => v.Contracts)
                .HasForeignKey(c => c.VendorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Contract>()
                .Property(c => c.Value)
                .HasPrecision(18, 2);

            modelBuilder.Entity<ContractPayment>()
                .Property(p => p.Amount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<ContractApproval>()
                .HasOne(a => a.Approver)
                .WithMany()
                .HasForeignKey(a => a.ApproverId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ContractHistory>()
                .HasOne(h => h.ChangedBy)
                .WithMany()
                .HasForeignKey(h => h.ChangedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ContractRenewal>()
                .HasOne(r => r.Contract)
                .WithMany(c => c.Renewals)
                .HasForeignKey(r => r.ContractId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ContractRenewal>()
                .HasOne(r => r.RenewedBy)
                .WithMany()
                .HasForeignKey(r => r.RenewedById)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<ContractRenewal>()
                .Property(r => r.PreviousTotalCost)
                .HasPrecision(18, 2);

            modelBuilder.Entity<ContractRenewal>()
                .Property(r => r.NewTotalCost)
                .HasPrecision(18, 2);

            // Asset -> Contract Relationship
            modelBuilder.Entity<ServiceCore.Models.Asset>()
                .HasOne(a => a.Contract)
                .WithMany()
                .HasForeignKey(a => a.ContractId)
                .OnDelete(DeleteBehavior.Restrict);

            // Project -> Contract Relationship
            modelBuilder.Entity<Project>()
                .HasOne(p => p.Contract)
                .WithMany()
                .HasForeignKey(p => p.ContractId)
                .OnDelete(DeleteBehavior.Restrict);

            // Ticket -> Contract Relationship
            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Contract)
                .WithMany(c => c.Tickets)
                .HasForeignKey(t => t.ContractId)
                .OnDelete(DeleteBehavior.Restrict);

            // Ticket Links
            modelBuilder.Entity<TicketLink>()
                .HasOne(tl => tl.SourceTicket)
                .WithMany(t => t.LinkedFrom)
                .HasForeignKey(tl => tl.SourceTicketId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TicketLink>()
                .HasOne(tl => tl.TargetTicket)
                .WithMany(t => t.LinkedTo)
                .HasForeignKey(tl => tl.TargetTicketId)
                .OnDelete(DeleteBehavior.Restrict);

            // Problem Module
            modelBuilder.Entity<Problem>()
                .HasOne(p => p.AssignedTo)
                .WithMany()
                .HasForeignKey(p => p.AssignedToId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Problem>()
                .HasOne(p => p.Creator)
                .WithMany()
                .HasForeignKey(p => p.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProblemIncident>()
                .HasOne(pi => pi.Problem)
                .WithMany(p => p.LinkedIncidents)
                .HasForeignKey(pi => pi.ProblemId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ProblemIncident>()
                .HasOne(pi => pi.Ticket)
                .WithMany()
                .HasForeignKey(pi => pi.TicketId)
                .OnDelete(DeleteBehavior.Restrict);

            // Change Management Relationships
            modelBuilder.Entity<ChangeRequest>()
                .HasOne(c => c.RequestedBy)
                .WithMany()
                .HasForeignKey(c => c.RequestedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChangeRequest>()
                .HasOne(c => c.AssignedTo)
                .WithMany()
                .HasForeignKey(c => c.AssignedToId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChangeApproval>()
                .HasOne(a => a.Approver)
                .WithMany()
                .HasForeignKey(a => a.ApproverId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChangeTask>()
                .HasOne(t => t.AssignedTo)
                .WithMany()
                .HasForeignKey(t => t.AssignedToId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChangeAsset>()
                .HasOne(ca => ca.Asset)
                .WithMany()
                .HasForeignKey(ca => ca.AssetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Location Relationships
            modelBuilder.Entity<User>()
                .HasOne(u => u.Location)
                .WithMany(l => l.Users)
                .HasForeignKey(u => u.LocationId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Location)
                .WithMany(l => l.Tickets)
                .HasForeignKey(t => t.LocationId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<ServiceCore.Models.Asset>()
                .HasOne(a => a.Location)
                .WithMany(l => l.Assets)
                .HasForeignKey(a => a.LocationId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<ActivityLog>()
                .HasOne(a => a.Location)
                .WithMany()
                .HasForeignKey(a => a.LocationId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Notification>()
                .HasOne(n => n.Location)
                .WithMany()
                .HasForeignKey(n => n.LocationId)
                .OnDelete(DeleteBehavior.SetNull);

            // Monitoring Module
            modelBuilder.Entity<MonitoringAgent>()
                .HasIndex(a => new { a.DeviceName, a.SystemUser });

            modelBuilder.Entity<MonitoringAgent>()
                .HasIndex(a => a.AuthKey)
                .IsUnique();

            modelBuilder.Entity<MonitoringAgent>()
                .HasOne(a => a.HelporaUser)
                .WithMany()
                .HasForeignKey(a => a.HelporaUserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<MonitoringLog>()
                .HasOne(l => l.Agent)
                .WithMany()
                .HasForeignKey(l => l.AgentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ServiceCore.Models.Asset>()
                .HasOne(a => a.MonitoringAgent)
                .WithMany(m => m.Assets)
                .HasForeignKey(a => a.MonitoringAgentId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<HelpChatConversation>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<HelpChatMessage>()
                .HasOne(m => m.Conversation)
                .WithMany(c => c.Messages)
                .HasForeignKey(m => m.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<HelpChatAttachment>()
                .HasOne(a => a.Message)
                .WithMany(m => m.Attachments)
                .HasForeignKey(a => a.MessageId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<HelpChatAttachment>()
                .HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
