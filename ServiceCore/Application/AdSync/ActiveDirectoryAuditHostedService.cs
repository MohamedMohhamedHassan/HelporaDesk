using System.Management.Automation;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ServiceCore.Data;
using ServiceCore.Models;

namespace ServiceCore.Application.AdSync
{
    public class ActiveDirectoryAuditHostedService : BackgroundService
    {
        private static readonly int[] SecurityEventIds =
        {
            4624, 4625, 4634, 4647, 4740, 4720, 4722, 4723, 4724, 4725, 4726,
            4728, 4729, 4732, 4733, 4756, 4757, 4739, 4719, 1102
        };

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ActiveDirectoryAuditHostedService> _logger;
        private readonly ActiveDirectorySettings _settings;

        public ActiveDirectoryAuditHostedService(
            IServiceScopeFactory scopeFactory,
            ILogger<ActiveDirectoryAuditHostedService> logger,
            IOptions<ActiveDirectorySettings> settings)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _settings = settings.Value;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_settings.Enabled || !_settings.AuditEnabled)
            {
                _logger.LogInformation("Active Directory audit collector is disabled.");
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CollectAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Active Directory audit collection failed.");
                }

                var delay = TimeSpan.FromMinutes(Math.Max(1, _settings.AuditPollIntervalMinutes));
                await Task.Delay(delay, stoppingToken);
            }
        }

        private async Task CollectAsync(CancellationToken cancellationToken)
        {
            var domainControllers = _settings.EffectiveAuditDomainControllers;
            if (domainControllers.Count == 0)
            {
                _logger.LogWarning("Active Directory audit collector has no domain controller configured.");
                return;
            }

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ServiceCoreDbContext>();
            var lookback = TimeSpan.FromMinutes(Math.Max(5, _settings.AuditLookbackMinutes));
            var maxEvents = Math.Clamp(_settings.AuditMaxEventsPerPoll, 50, 5000);

            foreach (var domainController in domainControllers)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var events = await QuerySecurityEventsAsync(domainController, lookback, maxEvents, cancellationToken);
                foreach (var auditEvent in events)
                {
                    var exists = await db.ActiveDirectoryAuditEvents.AnyAsync(e =>
                        e.DomainController == auditEvent.DomainController &&
                        e.EventRecordId == auditEvent.EventRecordId,
                        cancellationToken);

                    if (exists) continue;

                    db.ActiveDirectoryAuditEvents.Add(auditEvent);
                    db.MonitoringLogs.Add(await CreateMonitoringLogAsync(db, auditEvent, cancellationToken));
                }

                await db.SaveChangesAsync(cancellationToken);
            }
        }

        private static async Task<List<ActiveDirectoryAuditEvent>> QuerySecurityEventsAsync(
            string domainController,
            TimeSpan lookback,
            int maxEvents,
            CancellationToken cancellationToken)
        {
            return await Task.Run(() =>
            {
                using var ps = PowerShell.Create();
                var filter = new Dictionary<string, object>
                {
                    ["LogName"] = "Security",
                    ["Id"] = SecurityEventIds,
                    ["StartTime"] = DateTime.Now.Subtract(lookback)
                };

                ps.AddCommand("Get-WinEvent")
                    .AddParameter("FilterHashtable", filter)
                    .AddParameter("MaxEvents", maxEvents)
                    .AddParameter("ErrorAction", "Stop");

                if (!string.IsNullOrWhiteSpace(domainController) && !IsLocalComputer(domainController))
                {
                    ps.AddParameter("ComputerName", domainController);
                }

                var results = ps.Invoke();
                if (ps.HadErrors)
                {
                    var error = ps.Streams.Error.FirstOrDefault();
                    throw new InvalidOperationException(error?.Exception.Message ?? "Get-WinEvent failed.");
                }

                return results
                    .Select(result => MapEvent(result, domainController))
                    .Where(evt => evt != null)
                    .Select(evt => evt!)
                    .ToList();
            }, cancellationToken);
        }

        private static ActiveDirectoryAuditEvent? MapEvent(PSObject record, string configuredDomainController)
        {
            var eventId = GetInt(record, "Id");
            var recordId = GetLong(record, "RecordId");
            var timeCreated = GetDate(record, "TimeCreated") ?? DateTime.UtcNow;
            var machineName = GetString(record, "MachineName") ?? configuredDomainController;
            var values = GetEventPropertyValues(record);
            var classification = Classify(eventId, values);

            if (recordId == 0 || string.IsNullOrWhiteSpace(classification.Category))
            {
                return null;
            }

            return new ActiveDirectoryAuditEvent
            {
                EventId = eventId,
                EventRecordId = recordId,
                DomainController = machineName,
                Category = classification.Category,
                Severity = classification.Severity,
                Actor = classification.Actor,
                TargetAccount = classification.Target,
                SourceIpAddress = classification.SourceIp,
                WorkstationName = classification.Workstation,
                LogonType = classification.LogonType,
                ObjectName = classification.ObjectName,
                Message = GetString(record, "Message"),
                RawPropertiesJson = JsonSerializer.Serialize(values),
                EventTimeUtc = timeCreated.Kind == DateTimeKind.Utc ? timeCreated : timeCreated.ToUniversalTime(),
                CollectedAt = DateTime.UtcNow
            };
        }

        private static async Task<MonitoringLog> CreateMonitoringLogAsync(ServiceCoreDbContext db, ActiveDirectoryAuditEvent auditEvent, CancellationToken cancellationToken)
        {
            var agent = await db.MonitoringAgents.FirstOrDefaultAsync(a =>
                a.DeviceName == auditEvent.DomainController &&
                a.SystemUser == "AD Audit Collector",
                cancellationToken);

            if (agent == null)
            {
                agent = new MonitoringAgent
                {
                    DeviceName = auditEvent.DomainController,
                    SystemUser = "AD Audit Collector",
                    OsPlatform = "Windows Server",
                    LastPing = DateTime.UtcNow,
                    Version = "AD-Audit"
                };
                db.MonitoringAgents.Add(agent);
            }
            else
            {
                agent.LastPing = DateTime.UtcNow;
            }

            var metadata = JsonSerializer.Serialize(new
            {
                auditEvent.EventId,
                auditEvent.EventRecordId,
                auditEvent.Category,
                auditEvent.Actor,
                auditEvent.TargetAccount,
                auditEvent.SourceIpAddress,
                auditEvent.WorkstationName,
                auditEvent.LogonType,
                auditEvent.ObjectName,
                auditEvent.DomainController
            });

            return new MonitoringLog
            {
                Agent = agent,
                Timestamp = auditEvent.EventTimeUtc,
                LogType = "AD_Audit",
                Severity = auditEvent.Severity,
                Content = BuildContent(auditEvent),
                Metadata = metadata
            };
        }

        private static string BuildContent(ActiveDirectoryAuditEvent auditEvent)
        {
            var target = string.IsNullOrWhiteSpace(auditEvent.TargetAccount) ? "unknown target" : auditEvent.TargetAccount;
            var actor = string.IsNullOrWhiteSpace(auditEvent.Actor) ? "unknown actor" : auditEvent.Actor;
            return $"{auditEvent.Category}: {target} by {actor}";
        }

        private static EventClassification Classify(int eventId, IReadOnlyList<string?> values)
        {
            return eventId switch
            {
                4624 => LogonEvent("Successful Logon", values, false),
                4625 => LogonEvent("Failed Logon", values, true),
                4634 => new("Logoff", "Info", At(values, 1), At(values, 1), null, null, LogonTypeName(At(values, 4)), null),
                4647 => new("User Initiated Logoff", "Info", At(values, 1), At(values, 1), null, null, null, null),
                4740 => new("Account Lockout", "Critical", At(values, 4), At(values, 0), null, At(values, 1), null, null),
                4720 => AccountChange("User Created", values),
                4722 => AccountChange("User Enabled", values),
                4723 => AccountChange("Password Change Attempt", values),
                4724 => AccountChange("Password Reset", values),
                4725 => AccountChange("User Disabled", values),
                4726 => AccountChange("User Deleted", values),
                4728 or 4732 or 4756 => GroupChange("Group Member Added", values),
                4729 or 4733 or 4757 => GroupChange("Group Member Removed", values),
                4739 => new("Domain Policy Changed", "Critical", At(values, 4), At(values, 0), null, null, null, At(values, 0)),
                4719 => new("Audit Policy Changed", "Critical", At(values, 1), At(values, 1), null, null, null, "Audit Policy"),
                1102 => new("Security Log Cleared", "Critical", At(values, 1), At(values, 1), null, null, null, "Security Log"),
                _ => new("Directory Security Event", "Info", null, null, null, null, null, null)
            };
        }

        private static EventClassification AccountChange(string category, IReadOnlyList<string?> values) =>
            new(category, category.Contains("Deleted") || category.Contains("Disabled") || category.Contains("Reset") ? "Critical" : "Warning",
                At(values, 4), At(values, 0), null, null, null, At(values, 0));

        private static EventClassification LogonEvent(string category, IReadOnlyList<string?> values, bool failed)
        {
            var target = At(values, 5);
            var actor = At(values, 1);
            var sourceIp = failed ? At(values, 19) : At(values, 18);
            var workstation = failed ? At(values, 13) : At(values, 11);
            var logonType = LogonTypeName(failed ? At(values, 10) : At(values, 8));
            var eventCategory = logonType == "Remote Desktop"
                ? failed ? "Failed Remote Desktop Logon" : "Remote Desktop Logon"
                : category;

            return new(eventCategory, failed ? "Warning" : "Info", actor, target, sourceIp, workstation, logonType, null);
        }

        private static EventClassification GroupChange(string category, IReadOnlyList<string?> values) =>
            new(category, "Warning", At(values, 6), At(values, 0), null, null, null, At(values, 2));

        private static string? At(IReadOnlyList<string?> values, int index) =>
            index >= 0 && index < values.Count ? values[index] : null;

        private static IReadOnlyList<string?> GetEventPropertyValues(PSObject record)
        {
            var properties = record.Properties["Properties"]?.Value as System.Collections.IEnumerable;
            if (properties == null) return Array.Empty<string?>();

            var values = new List<string?>();
            foreach (var property in properties)
            {
                var wrapped = PSObject.AsPSObject(property);
                values.Add(wrapped.Properties["Value"]?.Value?.ToString());
            }

            return values;
        }

        private static string? GetString(PSObject record, string name) => record.Properties[name]?.Value?.ToString();

        private static int GetInt(PSObject record, string name) =>
            int.TryParse(GetString(record, name), out var value) ? value : 0;

        private static long GetLong(PSObject record, string name) =>
            long.TryParse(GetString(record, name), out var value) ? value : 0;

        private static DateTime? GetDate(PSObject record, string name) =>
            record.Properties[name]?.Value is DateTime value ? value : null;

        private static bool IsLocalComputer(string computerName) =>
            computerName.Equals(".", StringComparison.OrdinalIgnoreCase) ||
            computerName.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
            computerName.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase);

        private static string? LogonTypeName(string? raw) => raw switch
        {
            "2" => "Interactive",
            "3" => "Network",
            "7" => "Unlock",
            "10" => "Remote Desktop",
            "11" => "Cached Interactive",
            _ => raw
        };

        private sealed record EventClassification(
            string Category,
            string Severity,
            string? Actor,
            string? Target,
            string? SourceIp,
            string? Workstation,
            string? LogonType,
            string? ObjectName);
    }
}
