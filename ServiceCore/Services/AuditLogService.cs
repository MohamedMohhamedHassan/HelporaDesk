using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using ServiceCore.Data;
using ServiceCore.Infrastructure.Repositories;
using ServiceCore.Models;

namespace ServiceCore.Services
{
    public interface IAuditLogService
    {
        Task LogAsync(ClaimsPrincipal user, HttpContext httpContext, string action, string? entityType = null, string? entityId = null, object? oldValue = null, object? newValue = null);
    }

    public class AuditLogService : IAuditLogService
    {
        private readonly IAuditLogRepository _auditLogs;
        private readonly IServiceScopeFactory _scopeFactory;

        public AuditLogService(IAuditLogRepository auditLogs, IServiceScopeFactory scopeFactory)
        {
            _auditLogs = auditLogs;
            _scopeFactory = scopeFactory;
        }

        public async Task LogAsync(ClaimsPrincipal user, HttpContext httpContext, string action, string? entityType = null, string? entityId = null, object? oldValue = null, object? newValue = null)
        {
            var actor = user.Identity?.Name
                ?? user.FindFirstValue(ClaimTypes.Email)
                ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? "Unknown";

            await _auditLogs.AddAsync(new AuditLog
            {
                Actor = actor,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                OldValue = Serialize(oldValue),
                NewValue = Serialize(newValue),
                IpAddress = httpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.UtcNow
            });

            try
            {
                var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(userIdStr, out int userId))
                {
                    // Skip ActivityLog if we already processed a manual log in this request
                    if (httpContext.Items.ContainsKey("ActivityLogAdded"))
                    {
                        return;
                    }

                    var newJsonStr = Serialize(newValue);
                    bool isFilterLog = newJsonStr != null && newJsonStr.Contains("\"Method\"") && newJsonStr.Contains("\"Route\"");

                    var (humanAction, humanDescription) = await BuildHumanReadableAsync(
                        action, entityType, entityId, oldValue, newValue, isFilterLog, _scopeFactory);

                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<ServiceCoreDbContext>();

                    db.ActivityLogs.Add(new ActivityLog
                    {
                        UserId = userId,
                        Action = humanAction,
                        Description = humanDescription
                    });

                    await db.SaveChangesAsync();

                    if (!isFilterLog)
                    {
                        httpContext.Items["ActivityLogAdded"] = true;
                    }
                }
            }
            catch
            {
                // Ignore sync errors to not block the main request
            }
        }

        /// <summary>
        /// Builds a human-readable action label and detailed description.
        /// When oldValue and newValue are provided, produces a field-by-field diff.
        /// </summary>
        private static async Task<(string action, string description)> BuildHumanReadableAsync(
            string rawAction, string? entityType, string? entityId, object? oldValue, object? newValue, bool isFilterLog, IServiceScopeFactory scopeFactory)
        {
            var actionMap = new Dictionary<string, (string verb, string noun)>(StringComparer.OrdinalIgnoreCase)
            {
                // Tasks
                ["Tasks.Create"]                    = ("Created Task",              "Task"),
                ["Task.Created"]                    = ("Created Task",              "Task"),
                ["Tasks.Edit"]                      = ("Updated Task",              "Task"),
                ["Task.Updated"]                    = ("Updated Task",              "Task"),
                ["Tasks.Delete"]                    = ("Deleted Task",              "Task"),
                ["Task.Deleted"]                    = ("Deleted Task",              "Task"),
                ["Tasks.DeleteConfirmed"]           = ("Deleted Task",              "Task"),
                ["Tasks.AddComment"]                = ("Commented on Task",         "Task"),
                ["Tasks.UploadAttachment"]          = ("Uploaded Attachment",       "Task"),
                ["Tasks.DownloadAttachment"]        = ("Downloaded Attachment",     "Task"),
                ["Tasks.DownloadAttachmentPublic"]  = ("Downloaded Attachment",     "Task"),
                ["Task.CommentAttachmentDownloaded"]= ("Downloaded Comment File",   "Task"),
                ["Tasks.DeleteAttachment"]          = ("Deleted Attachment",        "Task"),
                ["Tasks.PreviewAttachment"]         = ("Previewed Attachment",      "Task"),
                ["Tasks.UpdateStatus"]              = ("Updated Task Status",       "Task"),
                ["Tasks.MoveKanban"]                = ("Moved Task on Kanban",      "Task"),
                // Projects
                ["Projects.Create"]                 = ("Created Project",           "Project"),
                ["Projects.Edit"]                   = ("Updated Project",           "Project"),
                ["Projects.Delete"]                 = ("Deleted Project",           "Project"),
                // Tickets
                ["Tickets.Create"]                  = ("Created Ticket",            "Ticket"),
                ["Tickets.Edit"]                    = ("Updated Ticket",            "Ticket"),
                ["Tickets.Delete"]                  = ("Deleted Ticket",            "Ticket"),
                ["Tickets.Close"]                   = ("Closed Ticket",             "Ticket"),
                ["Tickets.Reopen"]                  = ("Reopened Ticket",           "Ticket"),
                // Assets
                ["Assets.Create"]                   = ("Created Asset",             "Asset"),
                ["Assets.Edit"]                     = ("Updated Asset",             "Asset"),
                ["Assets.Delete"]                   = ("Deleted Asset",             "Asset"),
                // Users
                ["UsersManager.Create"]             = ("Created User",              "User"),
                ["UsersManager.Edit"]               = ("Updated User",              "User"),
                ["UsersManager.Delete"]             = ("Deleted User",              "User"),
                // Solutions
                ["Solutions.Create"]                = ("Created Solution",          "Solution"),
                ["Solutions.Edit"]                  = ("Updated Solution",          "Solution"),
                ["Solutions.Delete"]                = ("Deleted Solution",          "Solution"),
                // Contracts
                ["Contracts.Create"]                = ("Created Contract",          "Contract"),
                ["Contracts.Edit"]                  = ("Updated Contract",          "Contract"),
                ["Contracts.Delete"]                = ("Deleted Contract",          "Contract"),
                // Vendors
                ["Vendors.Create"]                  = ("Created Vendor",            "Vendor"),
                ["Vendors.Edit"]                    = ("Updated Vendor",            "Vendor"),
                ["Vendors.Delete"]                  = ("Deleted Vendor",            "Vendor"),
                // Changes
                ["Changes.Create"]                  = ("Created Change Request",    "Change Request"),
                ["Changes.Edit"]                    = ("Updated Change Request",    "Change Request"),
                ["Changes.Delete"]                  = ("Deleted Change Request",    "Change Request"),
                // Problems
                ["Problems.Create"]                 = ("Created Problem",           "Problem"),
                ["Problems.Edit"]                   = ("Updated Problem",           "Problem"),
                ["Problems.Delete"]                 = ("Deleted Problem",           "Problem"),
                // Monitoring
                ["Monitoring.LiveScreen"]           = ("Viewed Live Screen",        "Monitor"),
                ["Monitoring.RemoteControl"]        = ("Started Remote Control",    "Monitor"),
                ["Monitoring.FileExplorer"]         = ("Accessed File Explorer",    "Monitor"),
                // Active Directory
                ["Enterprise.Sync"]                 = ("Synced Active Directory",   "Active Directory"),
                ["Enterprise.EditUser"]             = ("Updated AD User",           "Active Directory"),
                ["Enterprise.AuditLogs"]            = ("Viewed AD Audit Logs",      "Active Directory"),
                // Reports
                ["Reports.Export"]                  = ("Exported Report",           "Report"),
                ["Reports.Print"]                   = ("Printed Report",            "Report"),
                // Kanban
                ["Kanban.Move"]                     = ("Moved Kanban Card",         "Task"),
                // Locations
                ["Locations.Create"]                = ("Created Location",          "Location"),
                ["Locations.Edit"]                  = ("Updated Location",          "Location"),
                ["Locations.Delete"]                = ("Deleted Location",          "Location"),
                // Account
                ["Account.Login"]                   = ("Logged In",                 "Account"),
                ["Account.Logout"]                  = ("Logged Out",                "Account"),
            };

            string friendlyAction;
            string noun;

            if (actionMap.TryGetValue(rawAction, out var mapped))
            {
                (friendlyAction, noun) = mapped;
            }
            else
            {
                var parts = rawAction.Split('.');
                if (parts.Length >= 2)
                {
                    var verbWord = parts[1].ToLowerInvariant() switch
                    {
                        "create" or "createconfirmed"           => "Created",
                        "edit"   or "editconfirmed"             => "Updated",
                        "delete" or "deleteconfirmed"           => "Deleted",
                        "download" or "downloadattachment"      => "Downloaded",
                        "preview" or "previewattachment"        => "Previewed",
                        "upload"  or "uploadattachment"         => "Uploaded",
                        "print"                                 => "Printed",
                        "export"                                => "Exported",
                        "move"                                  => "Moved",
                        "close"                                 => "Closed",
                        "reopen"                                => "Reopened",
                        "sync"                                  => "Synced",
                        _                                       => parts[1]
                    };
                    noun = SplitCamelCase(parts[0].TrimEnd('s'));
                    friendlyAction = $"{verbWord} {noun}";
                }
                else
                {
                    return (rawAction, $"Action '{rawAction}' was performed.");
                }
            }

            var idPart = "";

            // Always try to get the title/name for display
            string titleName = "";
            if (newValue != null)
                titleName = ExtractField(newValue, "Title") ?? ExtractField(newValue, "Name") ?? "";
            if (string.IsNullOrEmpty(titleName) && oldValue != null)
                titleName = ExtractField(oldValue, "Title") ?? ExtractField(oldValue, "Name") ?? "";
            // If still empty (filter log or no embedded name), look it up in DB
            if (string.IsNullOrEmpty(titleName))
                titleName = await GetEntityTitleAsync(scopeFactory, entityType, entityId) ?? "";

            var titlePart = string.IsNullOrEmpty(titleName) ? "" : $" '{titleName}'";

            // If we have both old and new, try to build a diff description
            if (oldValue != null && newValue != null && !isFilterLog)
            {
                var diffLines = BuildDiff(oldValue, newValue, noun);
                if (diffLines.Count > 0)
                {
                    var sb = new StringBuilder();
                    sb.AppendLine($"{noun}{titlePart} was updated. Changes:");
                    foreach (var line in diffLines)
                        sb.AppendLine($"  • {line}");
                    return (friendlyAction, sb.ToString().TrimEnd());
                }
            }

            if (isFilterLog)
            {
                return (friendlyAction, $"{noun}{titlePart}{idPart} was {GetPastTense(friendlyAction)}.");
            }

            // If only newValue (create)
            if (newValue != null && oldValue == null)
            {
                var summary = BuildCreateSummary(newValue, noun);
                return (friendlyAction, string.IsNullOrEmpty(summary) && string.IsNullOrEmpty(titleName)
                    ? $"{noun}{idPart} was created."
                    : string.IsNullOrEmpty(summary) ? $"{noun}{titlePart}{idPart} was created." : $"{noun}{titlePart}{idPart} was created. {summary}");
            }

            // Delete with old value
            if (oldValue != null && newValue == null)
            {
                return (friendlyAction, $"{noun}{titlePart}{idPart} was deleted.");
            }

            return (friendlyAction, $"{noun}{titlePart}{idPart} was {GetPastTense(friendlyAction)}.");
        }

        private static async Task<string?> GetEntityTitleAsync(IServiceScopeFactory scopeFactory, string? entityType, string? entityId)
        {
            if (string.IsNullOrEmpty(entityType) || string.IsNullOrEmpty(entityId)) return null;
            if (!int.TryParse(entityId, out int id)) return null;

            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ServiceCoreDbContext>();
                return entityType switch
                {
                    "Task" or "ProjectTask" => (await db.ProjectTasks.FindAsync(id))?.Title,
                    "Project" => (await db.Projects.FindAsync(id))?.Name,
                    "Ticket" => (await db.Tickets.FindAsync(id))?.Subject,
                    "Asset" => (await db.Assets.FindAsync(id))?.Name,
                    "Solution" => (await db.Solutions.FindAsync(id))?.Title,
                    "Contract" => (await db.Contracts.FindAsync(id))?.Name,
                    "Vendor" => (await db.Vendors.FindAsync(id))?.Name,
                    "Change" or "ChangeRequest" => (await db.ChangeRequests.FindAsync(id))?.Title,
                    "Problem" => (await db.Problems.FindAsync(id))?.Title,
                    "Location" => (await db.Locations.FindAsync(id))?.Name,
                    "User" => (await db.Users.FindAsync(id))?.Name,
                    _ => null
                };
            }
            catch { return null; }
        }

        /// <summary>
        /// Compares two objects as JSON and returns human-readable change lines.
        /// Handles flat fields, arrays of people (Assignees, FollowUpMembers, ExecutiveMembers).
        /// </summary>
        private static List<string> BuildDiff(object oldObj, object newObj, string context)
        {
            var changes = new List<string>();

            try
            {
                var oldJson = Serialize(oldObj) ?? "{}";
                var newJson = Serialize(newObj) ?? "{}";

                var oldNode = JsonNode.Parse(oldJson) as JsonObject;
                var newNode = JsonNode.Parse(newJson) as JsonObject;

                if (oldNode == null || newNode == null) return changes;

                // Fields with friendly display names
                var fieldNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Title"]           = "Title",
                    ["Description"]     = "Description",
                    ["Status"]          = "Status",
                    ["Priority"]        = "Priority",
                    ["DueDate"]         = "Due Date",
                    ["MilestoneId"]     = "Milestone",
                    ["ProjectId"]       = "Project",
                    ["AssigneeId"]      = "Primary Assignee",
                    ["Name"]            = "Name",
                    ["Department"]      = "Department",
                    ["Role"]            = "Role",
                    ["Email"]           = "Email",
                    ["StartDate"]       = "Start Date",
                    ["EndDate"]         = "End Date",
                };

                // Array fields that represent people lists
                var peopleArrayFields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Assignees"]         = "Assignees",
                    ["FollowUpMembers"]   = "Follow-Up Members",
                    ["ExecutiveMembers"]  = "Executive Members",
                    ["TeamMembers"]       = "Team Members",
                };

                foreach (var key in oldNode.Select(k => k.Key).Union(newNode.Select(k => k.Key)).Distinct())
                {
                    if (peopleArrayFields.TryGetValue(key, out var listLabel))
                    {
                        var oldArr = oldNode[key] as JsonArray;
                        var newArr = newNode[key] as JsonArray;
                        var oldNames = ExtractNames(oldArr);
                        var newNames = ExtractNames(newArr);

                        var added = newNames.Except(oldNames).ToList();
                        var removed = oldNames.Except(newNames).ToList();

                        if (added.Any())
                            changes.Add($"{listLabel} added: {string.Join(", ", added)}");
                        if (removed.Any())
                            changes.Add($"{listLabel} removed: {string.Join(", ", removed)}");
                        continue;
                    }

                    if (!fieldNames.TryGetValue(key, out var fieldLabel)) continue;

                    var oldVal = oldNode[key]?.ToString() ?? "";
                    var newVal = newNode[key]?.ToString() ?? "";

                    if (string.Equals(oldVal, newVal, StringComparison.Ordinal)) continue;

                    // Format description as truncated if too long
                    if (key.Equals("Description", StringComparison.OrdinalIgnoreCase))
                    {
                        var oldTrunc = Truncate(oldVal, 80);
                        var newTrunc = Truncate(newVal, 80);
                        changes.Add($"{fieldLabel} changed from \"{oldTrunc}\" → \"{newTrunc}\"");
                    }
                    else
                    {
                        // For dates, format nicely
                        if ((key.Contains("Date") || key.Contains("At")) &&
                            DateTime.TryParse(oldVal, out var dtOld) && DateTime.TryParse(newVal, out var dtNew))
                        {
                            changes.Add($"{fieldLabel} changed from {dtOld:dd MMM yyyy} → {dtNew:dd MMM yyyy}");
                        }
                        else
                        {
                            var oldDisplay = string.IsNullOrEmpty(oldVal) ? "(none)" : oldVal;
                            var newDisplay = string.IsNullOrEmpty(newVal) ? "(none)" : newVal;
                            changes.Add($"{fieldLabel} changed from \"{oldDisplay}\" → \"{newDisplay}\"");
                        }
                    }
                }
            }
            catch
            {
                // Silently ignore diff errors
            }

            return changes;
        }

        private static List<string> ExtractNames(JsonArray? arr)
        {
            if (arr == null) return new List<string>();
            var names = new List<string>();
            foreach (var item in arr)
            {
                if (item is not JsonObject obj) continue;
                var name = obj["Name"]?.ToString()
                    ?? obj["name"]?.ToString()
                    ?? obj["Email"]?.ToString()
                    ?? obj["email"]?.ToString();
                if (!string.IsNullOrEmpty(name)) names.Add(name);
            }
            return names;
        }

        private static string BuildCreateSummary(object newObj, string context)
        {
            try
            {
                var json = Serialize(newObj) ?? "{}";
                var node = JsonNode.Parse(json) as JsonObject;
                if (node == null) return "";

                var title = node["Title"]?.ToString() ?? node["Name"]?.ToString();
                return string.IsNullOrEmpty(title) ? "" : $"Name: \"{title}\".";
            }
            catch { return ""; }
        }

        private static string? ExtractField(object obj, string field)
        {
            try
            {
                var json = Serialize(obj) ?? "{}";
                var node = JsonNode.Parse(json) as JsonObject;
                return node?[field]?.ToString();
            }
            catch { return null; }
        }

        private static string Truncate(string s, int max) =>
            s.Length <= max ? s : s[..max] + "…";

        private static string GetPastTense(string verb)
        {
            var first = verb.Split(' ')[0].ToLower();
            return first.EndsWith("ed") ? first : first + "ed";
        }

        private static string SplitCamelCase(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            var result = System.Text.RegularExpressions.Regex.Replace(input, "(\\B[A-Z])", " $1");
            return char.ToUpper(result[0]) + result[1..];
        }

        private static string? Serialize(object? value)
        {
            if (value == null) return null;
            if (value is string text) return text;
            return JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = false });
        }
    }
}
