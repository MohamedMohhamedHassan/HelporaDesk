using System.DirectoryServices.Protocols;
using System.Net;
using System.Security.Principal;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ServiceCore.Application.AdSync;
using ServiceCore.Data;
using ServiceCore.Hubs;
using ServiceCore.Infrastructure.Repositories;
using ServiceCore.Models;
using Microsoft.AspNetCore.SignalR;

namespace ServiceCore.Infrastructure.ActiveDirectory
{
    public interface IActiveDirectoryConnectionFactory
    {
        LdapConnection Create();
    }

    public interface IActiveDirectoryUserSyncService
    {
        Task<List<ActiveDirectoryUser>> DiscoverAsync(CancellationToken cancellationToken = default);
    }

    public interface IActiveDirectoryGroupSyncService
    {
        Task<List<ActiveDirectoryGroup>> DiscoverAsync(CancellationToken cancellationToken = default);
    }

    public interface IActiveDirectoryOuSyncService
    {
        Task<List<ActiveDirectoryOrganizationalUnit>> DiscoverAsync(CancellationToken cancellationToken = default);
    }

    public interface IGroupPolicySyncService
    {
        Task<List<GroupPolicy>> DiscoverAsync(IReadOnlyCollection<ActiveDirectoryOrganizationalUnit> ous, CancellationToken cancellationToken = default);
    }

    public interface IPermissionSyncOrchestrator
    {
        Task<SyncJob> RunAsync(string type = "Manual", CancellationToken cancellationToken = default);
    }

    public class ActiveDirectoryConnectionFactory : IActiveDirectoryConnectionFactory
    {
        private readonly ActiveDirectorySettings _settings;
        public ActiveDirectoryConnectionFactory(IOptions<ActiveDirectorySettings> options) => _settings = options.Value;

        public LdapConnection Create()
        {
            var server = _settings.EffectiveServer;
            if (string.IsNullOrWhiteSpace(server))
            {
                throw new InvalidOperationException("ActiveDirectory:LdapServer or ActiveDirectory:Server is required.");
            }

            var identifier = new LdapDirectoryIdentifier(server, _settings.UseSsl ? 636 : 389);
            var connection = new LdapConnection(identifier)
            {
                AuthType = AuthType.Negotiate,
                SessionOptions =
                {
                    ProtocolVersion = 3,
                    SecureSocketLayer = _settings.UseSsl
                }
            };

            if (!string.IsNullOrWhiteSpace(_settings.Username))
            {
                connection.Credential = new NetworkCredential(_settings.Username, _settings.Password, _settings.Domain);
            }

            connection.Bind();
            return connection;
        }
    }

    internal static class LdapValue
    {
        public static string? String(SearchResultEntry entry, string name)
        {
            if (!entry.Attributes.Contains(name) || entry.Attributes[name].Count == 0) return null;
            return entry.Attributes[name][0]?.ToString();
        }

        public static string Guid(SearchResultEntry entry)
        {
            if (!entry.Attributes.Contains("objectGUID") || entry.Attributes["objectGUID"].Count == 0) return System.Guid.NewGuid().ToString("D");
            var val = entry.Attributes["objectGUID"][0];
            if (val is byte[] bytes) return new Guid(bytes).ToString("D");
            if (val is string str) {
                if (System.Guid.TryParse(str, out var g)) return g.ToString("D");
                return str; // Fallback if it's somehow a string representation
            }
            return System.Guid.NewGuid().ToString("D");
        }

        public static string? Sid(SearchResultEntry entry)
        {
            if (!entry.Attributes.Contains("objectSid") || entry.Attributes["objectSid"].Count == 0) return null;
            var val = entry.Attributes["objectSid"][0];
            if (val is byte[] bytes) return new SecurityIdentifier(bytes, 0).Value;
            if (val is string str) return str;
            return null;
        }

        public static DateTime? FileTime(SearchResultEntry entry, string name)
        {
            var value = String(entry, name);
            return long.TryParse(value, out var ticks) && ticks > 0 ? DateTime.FromFileTimeUtc(ticks) : null;
        }

        public static int Int(SearchResultEntry entry, string name)
        {
            var value = String(entry, name);
            return int.TryParse(value, out var parsed) ? parsed : 0;
        }

        public static string[] Strings(SearchResultEntry entry, string name)
        {
            if (!entry.Attributes.Contains(name)) return Array.Empty<string>();
            return entry.Attributes[name].GetValues(typeof(string)).Cast<string>().ToArray();
        }
    }

    public abstract class LdapSearchService
    {
        private readonly IActiveDirectoryConnectionFactory _factory;
        private readonly ActiveDirectorySettings _settings;

        protected LdapSearchService(IActiveDirectoryConnectionFactory factory, IOptions<ActiveDirectorySettings> settings)
        {
            _factory = factory;
            _settings = settings.Value;
        }

        protected async Task<List<SearchResultEntry>> SearchAsync(string baseDn, string filter, string[] attributes, CancellationToken cancellationToken)
        {
            if (!_settings.Enabled) return new List<SearchResultEntry>();
            using var connection = _factory.Create();
            var request = new SearchRequest(baseDn, filter, SearchScope.Subtree, attributes);
            var response = await Task.Run(() => (SearchResponse)connection.SendRequest(request), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            return response.Entries.Cast<SearchResultEntry>().ToList();
        }

        protected string BaseDn => _settings.BaseDn ?? throw new InvalidOperationException("ActiveDirectory:BaseDn is required.");
    }

    public class ActiveDirectoryUserSyncService : LdapSearchService, IActiveDirectoryUserSyncService
    {
        public ActiveDirectoryUserSyncService(IActiveDirectoryConnectionFactory factory, IOptions<ActiveDirectorySettings> settings) : base(factory, settings) { }

        public async Task<List<ActiveDirectoryUser>> DiscoverAsync(CancellationToken cancellationToken = default)
        {
            var entries = await SearchAsync(BaseDn, "(&(objectCategory=person)(objectClass=user))",
                new[] { "sAMAccountName", "userPrincipalName", "displayName", "mail", "department", "title", "manager", "physicalDeliveryOfficeName", "distinguishedName", "objectGUID", "objectSid", "userAccountControl" },
                cancellationToken);

            return entries.Select(entry =>
            {
                var uac = LdapValue.Int(entry, "userAccountControl");
                return new ActiveDirectoryUser
                {
                    SamAccountName = LdapValue.String(entry, "sAMAccountName") ?? string.Empty,
                    UserPrincipalName = LdapValue.String(entry, "userPrincipalName"),
                    DisplayName = LdapValue.String(entry, "displayName"),
                    Email = LdapValue.String(entry, "mail"),
                    Department = LdapValue.String(entry, "department"),
                    JobTitle = LdapValue.String(entry, "title"),
                    ManagerDn = LdapValue.String(entry, "manager"),
                    OfficeLocation = LdapValue.String(entry, "physicalDeliveryOfficeName"),
                    DistinguishedName = LdapValue.String(entry, "distinguishedName") ?? entry.DistinguishedName,
                    ObjectGuid = LdapValue.Guid(entry),
                    ObjectSid = LdapValue.Sid(entry),
                    IsEnabled = (uac & 0x2) == 0,
                    LastSyncedAt = DateTime.UtcNow
                };
            }).Where(u => !string.IsNullOrWhiteSpace(u.SamAccountName)).ToList();
        }
    }

    public class ActiveDirectoryGroupSyncService : LdapSearchService, IActiveDirectoryGroupSyncService
    {
        public ActiveDirectoryGroupSyncService(IActiveDirectoryConnectionFactory factory, IOptions<ActiveDirectorySettings> settings) : base(factory, settings) { }

        public async Task<List<ActiveDirectoryGroup>> DiscoverAsync(CancellationToken cancellationToken = default)
        {
            var entries = await SearchAsync(BaseDn, "(&(objectCategory=group)(groupType:1.2.840.113556.1.4.803:=2147483648))",
                new[] { "name", "sAMAccountName", "distinguishedName", "objectGUID", "objectSid", "groupType", "description" },
                cancellationToken);

            return entries.Select(entry => new ActiveDirectoryGroup
            {
                Name = LdapValue.String(entry, "name") ?? LdapValue.String(entry, "sAMAccountName") ?? string.Empty,
                SamAccountName = LdapValue.String(entry, "sAMAccountName") ?? string.Empty,
                DistinguishedName = LdapValue.String(entry, "distinguishedName") ?? entry.DistinguishedName,
                ObjectGuid = LdapValue.Guid(entry),
                ObjectSid = LdapValue.Sid(entry),
                GroupType = LdapValue.String(entry, "groupType"),
                Description = LdapValue.String(entry, "description"),
                LastSyncedAt = DateTime.UtcNow
            }).Where(g => !string.IsNullOrWhiteSpace(g.SamAccountName)).ToList();
        }
    }

    public class ActiveDirectoryOuSyncService : LdapSearchService, IActiveDirectoryOuSyncService
    {
        public ActiveDirectoryOuSyncService(IActiveDirectoryConnectionFactory factory, IOptions<ActiveDirectorySettings> settings) : base(factory, settings) { }

        public async Task<List<ActiveDirectoryOrganizationalUnit>> DiscoverAsync(CancellationToken cancellationToken = default)
        {
            var entries = await SearchAsync(BaseDn, "(objectClass=organizationalUnit)",
                new[] { "ou", "distinguishedName", "objectGUID", "gPLink" },
                cancellationToken);

            return entries.Select(entry =>
            {
                var dn = LdapValue.String(entry, "distinguishedName") ?? entry.DistinguishedName;
                return new ActiveDirectoryOrganizationalUnit
                {
                    Name = LdapValue.String(entry, "ou") ?? dn,
                    DistinguishedName = dn,
                    ParentDistinguishedName = dn.Contains(',') ? dn[(dn.IndexOf(',') + 1)..] : null,
                    ObjectGuid = LdapValue.Guid(entry),
                    LinkedGroupPolicyIds = string.Join(",", GpoLinkParser.ExtractPolicyGuids(LdapValue.String(entry, "gPLink"))),
                    LastSyncedAt = DateTime.UtcNow
                };
            }).ToList();
        }
    }

    public class GroupPolicySyncService : LdapSearchService, IGroupPolicySyncService
    {
        public GroupPolicySyncService(IActiveDirectoryConnectionFactory factory, IOptions<ActiveDirectorySettings> settings) : base(factory, settings) { }

        public async Task<List<GroupPolicy>> DiscoverAsync(IReadOnlyCollection<ActiveDirectoryOrganizationalUnit> ous, CancellationToken cancellationToken = default)
        {
            var policyBase = $"CN=Policies,CN=System,{BaseDn}";
            var entries = await SearchAsync(policyBase, "(objectClass=groupPolicyContainer)",
                new[] { "displayName", "name", "distinguishedName", "flags", "gPCWQLFilter", "whenChanged", "uSNChanged" },
                cancellationToken);

            var ouLinks = ous
                .SelectMany(ou => (ou.LinkedGroupPolicyIds ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries).Select(guid => new { guid, ou.DistinguishedName }))
                .GroupBy(x => x.guid, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => string.Join("; ", g.Select(x => x.DistinguishedName)), StringComparer.OrdinalIgnoreCase);

            return entries.Select(entry =>
            {
                var rawName = LdapValue.String(entry, "name") ?? string.Empty;
                var guid = rawName.Trim('{', '}');
                var flags = LdapValue.Int(entry, "flags");
                return new GroupPolicy
                {
                    Name = LdapValue.String(entry, "displayName") ?? rawName,
                    Guid = guid,
                    DistinguishedName = LdapValue.String(entry, "distinguishedName") ?? entry.DistinguishedName,
                    Status = flags == 0 ? "Enabled" : "Disabled",
                    LinkedOuDn = ouLinks.TryGetValue(guid, out var linked) ? linked : null,
                    SecurityFiltering = null,
                    WmiFilter = LdapValue.String(entry, "gPCWQLFilter"),
                    LastModifiedAt = LdapValue.FileTime(entry, "whenChanged"),
                    ModifiedBy = LdapValue.String(entry, "uSNChanged"),
                    IsEnabled = flags == 0,
                    LastSyncedAt = DateTime.UtcNow
                };
            }).Where(g => !string.IsNullOrWhiteSpace(g.Guid)).ToList();
        }
    }

    public static class GpoLinkParser
    {
        private static readonly Regex GuidRegex = new(@"\{(?<guid>[0-9a-fA-F-]{36})\}", RegexOptions.Compiled);

        public static IEnumerable<string> ExtractPolicyGuids(string? gplink)
        {
            if (string.IsNullOrWhiteSpace(gplink)) yield break;
            foreach (Match match in GuidRegex.Matches(gplink))
            {
                yield return match.Groups["guid"].Value;
            }
        }
    }

    public class PermissionSyncOrchestrator : IPermissionSyncOrchestrator
    {
        private static readonly SemaphoreSlim SyncLock = new(1, 1);
        private readonly ServiceCoreDbContext _db;
        private readonly IActiveDirectoryUserSyncService _users;
        private readonly IActiveDirectoryGroupSyncService _groups;
        private readonly IActiveDirectoryOuSyncService _ous;
        private readonly IGroupPolicySyncService _gpos;
        private readonly IActiveDirectoryUserRepository _userRepository;
        private readonly IActiveDirectoryGroupRepository _groupRepository;
        private readonly IGroupPolicyRepository _gpoRepository;
        private readonly ISyncJobRepository _jobRepository;
        private readonly IHubContext<MonitoringHub> _hub;

        public PermissionSyncOrchestrator(
            ServiceCoreDbContext db,
            IActiveDirectoryUserSyncService users,
            IActiveDirectoryGroupSyncService groups,
            IActiveDirectoryOuSyncService ous,
            IGroupPolicySyncService gpos,
            IActiveDirectoryUserRepository userRepository,
            IActiveDirectoryGroupRepository groupRepository,
            IGroupPolicyRepository gpoRepository,
            ISyncJobRepository jobRepository,
            IHubContext<MonitoringHub> hub)
        {
            _db = db;
            _users = users;
            _groups = groups;
            _ous = ous;
            _gpos = gpos;
            _userRepository = userRepository;
            _groupRepository = groupRepository;
            _gpoRepository = gpoRepository;
            _jobRepository = jobRepository;
            _hub = hub;
        }

        public async Task<SyncJob> RunAsync(string type = "Manual", CancellationToken cancellationToken = default)
        {
            if (!await SyncLock.WaitAsync(0, cancellationToken))
            {
                return await _jobRepository.AddAsync(new SyncJob
                {
                    Type = type,
                    Status = "Skipped",
                    StartedAt = DateTime.UtcNow,
                    FinishedAt = DateTime.UtcNow,
                    ErrorMessage = "Another synchronization is already running."
                }, cancellationToken);
            }

            var job = await _jobRepository.AddAsync(new SyncJob { Type = type, Status = "Running", StartedAt = DateTime.UtcNow }, cancellationToken);
            try
            {
                await _hub.Clients.All.SendAsync("SyncStatusChanged", new { job.Id, job.Status, job.Type }, cancellationToken);

                var adUsers = await _users.DiscoverAsync(cancellationToken);
                var adGroups = await _groups.DiscoverAsync(cancellationToken);
                var adOus = await _ous.DiscoverAsync(cancellationToken);
                var policies = await _gpos.DiscoverAsync(adOus, cancellationToken);

                await _userRepository.UpsertRangeAsync(adUsers, cancellationToken);
                await _groupRepository.UpsertRangeAsync(adGroups, cancellationToken);
                await UpsertOusAsync(adOus, cancellationToken);
                await _gpoRepository.UpsertRangeAsync(policies, cancellationToken);
                var roleCount = await ConvertGroupsToRolesAsync(cancellationToken);
                var permissionCount = await EnsurePermissionsAsync(cancellationToken);

                job.UsersSynced = adUsers.Count;
                job.GroupsSynced = adGroups.Count;
                job.OusSynced = adOus.Count;
                job.GposSynced = policies.Count;
                job.MappingsGenerated = roleCount + permissionCount;
                job.Status = "Succeeded";
                job.FinishedAt = DateTime.UtcNow;
                await _jobRepository.UpdateAsync(job, cancellationToken);
                await _hub.Clients.All.SendAsync("SyncStatusChanged", new { job.Id, job.Status, job.Type }, cancellationToken);
                return job;
            }
            catch (Exception ex)
            {
                job.Status = "Failed";
                job.ErrorMessage = ex.Message;
                job.FinishedAt = DateTime.UtcNow;
                await _jobRepository.UpdateAsync(job, cancellationToken);
                await _hub.Clients.All.SendAsync("SyncStatusChanged", new { job.Id, job.Status, job.Type, job.ErrorMessage }, cancellationToken);
                return job;
            }
            finally
            {
                SyncLock.Release();
            }
        }

        private async Task UpsertOusAsync(IEnumerable<ActiveDirectoryOrganizationalUnit> ous, CancellationToken cancellationToken)
        {
            foreach (var incoming in ous)
            {
                var existing = await _db.ActiveDirectoryOrganizationalUnits.FirstOrDefaultAsync(ou => ou.ObjectGuid == incoming.ObjectGuid, cancellationToken);
                if (existing == null)
                {
                    _db.ActiveDirectoryOrganizationalUnits.Add(incoming);
                    continue;
                }

                existing.Name = incoming.Name;
                existing.DistinguishedName = incoming.DistinguishedName;
                existing.ParentDistinguishedName = incoming.ParentDistinguishedName;
                existing.LinkedGroupPolicyIds = incoming.LinkedGroupPolicyIds;
                existing.LastSyncedAt = incoming.LastSyncedAt;
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        private async Task<int> ConvertGroupsToRolesAsync(CancellationToken cancellationToken)
        {
            var count = 0;
            var groups = await _db.ActiveDirectoryGroups.AsNoTracking().ToListAsync(cancellationToken);
            foreach (var group in groups)
            {
                if (await _db.Roles.AnyAsync(r => r.Name == group.SamAccountName, cancellationToken)) continue;
                _db.Roles.Add(new Role
                {
                    Name = group.SamAccountName,
                    Description = $"AD security group: {group.Name}",
                    IsActiveDirectoryManaged = true,
                    SourceAdGroupSid = group.ObjectSid
                });
                count++;
            }

            await _db.SaveChangesAsync(cancellationToken);
            return count;
        }

        private async Task<int> EnsurePermissionsAsync(CancellationToken cancellationToken)
        {
            var modules = new[] { "Dashboard", "UserManagement", "Tickets", "Assets", "Projects", "Contracts", "Solutions", "Problems", "Changes", "Reports", "Monitoring", "Administration", "Warehouse", "Finance" };
            var actions = new[] { "Read", "Create", "Edit", "Delete", "Approve", "Export", "FullAccess" };
            var count = 0;

            foreach (var module in modules)
            {
                foreach (var action in actions)
                {
                    var key = $"{module}.{action}";
                    if (await _db.Permissions.AnyAsync(p => p.Key == key, cancellationToken)) continue;
                    _db.Permissions.Add(new Permission { Module = module, Action = action, Key = key, Description = $"{action} access for {module}" });
                    count++;
                }
            }

            await _db.SaveChangesAsync(cancellationToken);
            return count;
        }
    }
}
