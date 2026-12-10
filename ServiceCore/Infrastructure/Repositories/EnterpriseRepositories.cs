using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;

namespace ServiceCore.Infrastructure.Repositories
{
    public interface IActiveDirectoryUserRepository
    {
        Task<List<ActiveDirectoryUser>> ListAsync(CancellationToken cancellationToken = default);
        Task UpsertRangeAsync(IEnumerable<ActiveDirectoryUser> users, CancellationToken cancellationToken = default);
    }

    public interface IActiveDirectoryGroupRepository
    {
        Task<List<ActiveDirectoryGroup>> ListAsync(CancellationToken cancellationToken = default);
        Task UpsertRangeAsync(IEnumerable<ActiveDirectoryGroup> groups, CancellationToken cancellationToken = default);
    }

    public interface IGroupPolicyRepository
    {
        Task<List<GroupPolicy>> ListAsync(CancellationToken cancellationToken = default);
        Task UpsertRangeAsync(IEnumerable<GroupPolicy> policies, CancellationToken cancellationToken = default);
    }

    public interface IPermissionMappingRepository
    {
        Task<List<PolicyMapping>> ListAsync(CancellationToken cancellationToken = default);
        Task<PolicyMapping> AddAsync(PolicyMapping mapping, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(PolicyMapping mapping, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }

    public interface ISyncJobRepository
    {
        Task<SyncJob> AddAsync(SyncJob job, CancellationToken cancellationToken = default);
        Task UpdateAsync(SyncJob job, CancellationToken cancellationToken = default);
        Task<List<SyncJob>> RecentAsync(int take = 50, CancellationToken cancellationToken = default);
    }

    public interface IAuditLogRepository
    {
        Task AddAsync(AuditLog log, CancellationToken cancellationToken = default);
        Task<List<AuditLog>> RecentAsync(int take = 100, CancellationToken cancellationToken = default);
    }

    public class ActiveDirectoryUserRepository : IActiveDirectoryUserRepository
    {
        private readonly ServiceCoreDbContext _db;
        public ActiveDirectoryUserRepository(ServiceCoreDbContext db) => _db = db;
        public Task<List<ActiveDirectoryUser>> ListAsync(CancellationToken cancellationToken = default) =>
            _db.ActiveDirectoryUsers.AsNoTracking().OrderBy(u => u.SamAccountName).ToListAsync(cancellationToken);

        public async Task UpsertRangeAsync(IEnumerable<ActiveDirectoryUser> users, CancellationToken cancellationToken = default)
        {
            foreach (var incoming in users)
            {
                var existing = await _db.ActiveDirectoryUsers.FirstOrDefaultAsync(u => u.ObjectGuid == incoming.ObjectGuid, cancellationToken);
                if (existing == null)
                {
                    _db.ActiveDirectoryUsers.Add(incoming);
                    continue;
                }

                existing.SamAccountName = incoming.SamAccountName;
                existing.UserPrincipalName = incoming.UserPrincipalName;
                existing.DisplayName = incoming.DisplayName;
                existing.Email = incoming.Email;
                existing.Department = incoming.Department;
                existing.JobTitle = incoming.JobTitle;
                existing.ManagerDn = incoming.ManagerDn;
                existing.OfficeLocation = incoming.OfficeLocation;
                existing.DistinguishedName = incoming.DistinguishedName;
                existing.ObjectSid = incoming.ObjectSid;
                existing.IsEnabled = incoming.IsEnabled;
                existing.LastSyncedAt = incoming.LastSyncedAt;
            }

            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    public class ActiveDirectoryGroupRepository : IActiveDirectoryGroupRepository
    {
        private readonly ServiceCoreDbContext _db;
        public ActiveDirectoryGroupRepository(ServiceCoreDbContext db) => _db = db;
        public Task<List<ActiveDirectoryGroup>> ListAsync(CancellationToken cancellationToken = default) =>
            _db.ActiveDirectoryGroups.AsNoTracking().OrderBy(g => g.Name).ToListAsync(cancellationToken);

        public async Task UpsertRangeAsync(IEnumerable<ActiveDirectoryGroup> groups, CancellationToken cancellationToken = default)
        {
            foreach (var incoming in groups)
            {
                var existing = await _db.ActiveDirectoryGroups.FirstOrDefaultAsync(g => g.ObjectGuid == incoming.ObjectGuid, cancellationToken);
                if (existing == null)
                {
                    _db.ActiveDirectoryGroups.Add(incoming);
                    continue;
                }

                existing.Name = incoming.Name;
                existing.SamAccountName = incoming.SamAccountName;
                existing.DistinguishedName = incoming.DistinguishedName;
                existing.ObjectSid = incoming.ObjectSid;
                existing.GroupType = incoming.GroupType;
                existing.Description = incoming.Description;
                existing.LastSyncedAt = incoming.LastSyncedAt;
            }

            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    public class GroupPolicyRepository : IGroupPolicyRepository
    {
        private readonly ServiceCoreDbContext _db;
        public GroupPolicyRepository(ServiceCoreDbContext db) => _db = db;
        public Task<List<GroupPolicy>> ListAsync(CancellationToken cancellationToken = default) =>
            _db.GroupPolicies.AsNoTracking().OrderBy(g => g.Name).ToListAsync(cancellationToken);

        public async Task UpsertRangeAsync(IEnumerable<GroupPolicy> policies, CancellationToken cancellationToken = default)
        {
            foreach (var incoming in policies)
            {
                var existing = await _db.GroupPolicies.FirstOrDefaultAsync(g => g.Guid == incoming.Guid, cancellationToken);
                if (existing == null)
                {
                    _db.GroupPolicies.Add(incoming);
                    continue;
                }

                existing.Name = incoming.Name;
                existing.DistinguishedName = incoming.DistinguishedName;
                existing.Status = incoming.Status;
                existing.LinkedOuDn = incoming.LinkedOuDn;
                existing.SecurityFiltering = incoming.SecurityFiltering;
                existing.WmiFilter = incoming.WmiFilter;
                existing.LastModifiedAt = incoming.LastModifiedAt;
                existing.ModifiedBy = incoming.ModifiedBy;
                existing.IsEnabled = incoming.IsEnabled;
                existing.LastSyncedAt = incoming.LastSyncedAt;
            }

            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    public class PermissionMappingRepository : IPermissionMappingRepository
    {
        private readonly ServiceCoreDbContext _db;
        public PermissionMappingRepository(ServiceCoreDbContext db) => _db = db;

        public Task<List<PolicyMapping>> ListAsync(CancellationToken cancellationToken = default) =>
            _db.PolicyMappings
                .Include(m => m.GroupPolicy)
                .Include(m => m.ActiveDirectoryGroup)
                .AsNoTracking()
                .OrderBy(m => m.ApplicationModule)
                .ThenBy(m => m.PermissionAction)
                .ToListAsync(cancellationToken);

        public async Task<PolicyMapping> AddAsync(PolicyMapping mapping, CancellationToken cancellationToken = default)
        {
            _db.PolicyMappings.Add(mapping);
            await _db.SaveChangesAsync(cancellationToken);
            return mapping;
        }

        public async Task<bool> UpdateAsync(PolicyMapping mapping, CancellationToken cancellationToken = default)
        {
            var existing = await _db.PolicyMappings.FindAsync(new object?[] { mapping.Id }, cancellationToken);
            if (existing == null) return false;
            existing.GroupPolicyId = mapping.GroupPolicyId;
            existing.ActiveDirectoryGroupId = mapping.ActiveDirectoryGroupId;
            existing.ApplicationModule = mapping.ApplicationModule;
            existing.PermissionAction = mapping.PermissionAction;
            existing.IsEnabled = mapping.IsEnabled;
            existing.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var existing = await _db.PolicyMappings.FindAsync(new object?[] { id }, cancellationToken);
            if (existing == null) return false;
            _db.PolicyMappings.Remove(existing);
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
    }

    public class SyncJobRepository : ISyncJobRepository
    {
        private readonly ServiceCoreDbContext _db;
        public SyncJobRepository(ServiceCoreDbContext db) => _db = db;

        public async Task<SyncJob> AddAsync(SyncJob job, CancellationToken cancellationToken = default)
        {
            _db.SyncJobs.Add(job);
            await _db.SaveChangesAsync(cancellationToken);
            return job;
        }

        public Task UpdateAsync(SyncJob job, CancellationToken cancellationToken = default)
        {
            _db.SyncJobs.Update(job);
            return _db.SaveChangesAsync(cancellationToken);
        }

        public Task<List<SyncJob>> RecentAsync(int take = 50, CancellationToken cancellationToken = default) =>
            _db.SyncJobs.AsNoTracking().OrderByDescending(j => j.StartedAt).Take(take).ToListAsync(cancellationToken);
    }

    public class AuditLogRepository : IAuditLogRepository
    {
        private readonly ServiceCoreDbContext _db;
        public AuditLogRepository(ServiceCoreDbContext db) => _db = db;

        public async Task AddAsync(AuditLog log, CancellationToken cancellationToken = default)
        {
            _db.AuditLogs.Add(log);
            await _db.SaveChangesAsync(cancellationToken);
        }

        public Task<List<AuditLog>> RecentAsync(int take = 100, CancellationToken cancellationToken = default) =>
            _db.AuditLogs.AsNoTracking().OrderByDescending(a => a.CreatedAt).Take(take).ToListAsync(cancellationToken);
    }
}
