using System.Linq;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;

namespace ServiceCore.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly IConfiguration _configuration;

        public AdminController(ServiceCoreDbContext db, IPasswordHasher<User> passwordHasher, IConfiguration configuration)
        {
            _db = db;
            _passwordHasher = passwordHasher;
            _configuration = configuration;
        }

        private bool AppendOnlyHistoryEnabled => _configuration.GetValue<bool>("AccessControl:AppendOnlyHistoryEnabled");

        public async Task<IActionResult> Index()
        {
            ViewBag.Categories = await _db.TicketCategories
                .Include(c => c.Parent)
                .OrderBy(c => c.Name)
                .ToListAsync();
            ViewBag.Priorities = await _db.TicketPriorities.ToListAsync();
            ViewBag.Departments = await _db.Departments.ToListAsync();
            return View();
        }

        // Categories
        [HttpPost]
        public async Task<IActionResult> UpsertCategory(int? id, string name, int? parentId)
        {
            if (string.IsNullOrWhiteSpace(name)) return RedirectToAction(nameof(Index));

            if (id.HasValue && id > 0)
            {
                var cat = await _db.TicketCategories.FindAsync(id);
                if (cat != null)
                {
                    cat.Name = name;
                    cat.ParentId = parentId;
                }
            }
            else
            {
                _db.TicketCategories.Add(new TicketCategory { Name = name, ParentId = parentId });
            }
            await _db.SaveChangesAsync();

            // Log activity
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(userIdString, out int userIdInt);

            _db.ActivityLogs.Add(new ActivityLog
            {
                Action = (id.HasValue && id > 0) ? "Updated Category" : "Created Category",
                Description = $"{(id.HasValue && id > 0 ? "Updated" : "Created")} Ticket Category '{name}'.",
                UserId = userIdInt != 0 ? userIdInt : null
            });
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var cat = await _db.TicketCategories.FindAsync(id);
            if (cat == null) return NotFound();

            // Check if it has children or tickets
            var hasChildren = await _db.TicketCategories.AnyAsync(c => c.ParentId == id);
            var hasTickets = await _db.Tickets.AnyAsync(t => t.CategoryId == id);

            if (hasChildren || hasTickets)
            {
                // Simple error handling for now - could be improved with Toast or similar
                return RedirectToAction(nameof(Index));
            }

            _db.TicketCategories.Remove(cat);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // Priorities
        [HttpPost]
        public async Task<IActionResult> UpsertPriority(int? id, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return RedirectToAction(nameof(Index));

            if (id.HasValue && id > 0)
            {
                var prio = await _db.TicketPriorities.FindAsync(id);
                if (prio != null) prio.Name = name;
            }
            else
            {
                _db.TicketPriorities.Add(new TicketPriority { Name = name });
            }
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // Departments
        [HttpPost]
        public async Task<IActionResult> UpsertDepartment(int? id, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return RedirectToAction(nameof(Index));

            if (id.HasValue && id > 0)
            {
                var dept = await _db.Departments.FindAsync(id);
                if (dept != null) dept.Name = name;
            }
            else
            {
                _db.Departments.Add(new Department { Name = name });
            }
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // Role Management
        public async Task<IActionResult> ManageRoles()
        {
            var desiredRoles = new[] { "Admin", "Agent", "Technical", "Team Leader", "Member", "User" };

            var existingRoleNames = await _db.Roles.Select(r => r.Name).ToListAsync();

            var missing = desiredRoles.Except(existingRoleNames).ToList();

            if (missing.Any())
            {
                var map = new System.Collections.Generic.Dictionary<string, string>
                {
                    { "Admin", "Full system access" },
                    { "Agent", "Manage tickets and assets" },
                    { "Technical", "Technical support and infrastructure" },
                    { "Team Leader", "Department and team leadership" },
                    { "Member", "Organizational representative" },
                    { "User", "Standard requester access" }
                };

                foreach (var name in missing)
                {
                    var desc = map.ContainsKey(name) ? map[name] : string.Empty;
                    _db.Roles.Add(new Role { Name = name, Description = desc });
                }

                await _db.SaveChangesAsync();
            }

            // Seed Departments (added)
            var departments = new[] { "IT", "Engineering", "Sales", "Marketing", "HR" };
            foreach (var dept in departments)
            {
                if (!_db.Departments.Any(d => d.Name == dept))
                {
                    _db.Departments.Add(new Department { Name = dept });
                }
            }
            await _db.SaveChangesAsync();

            var roles = await _db.Roles.ToListAsync();
            return View(roles);
        }

        [HttpPost]
        public async Task<IActionResult> CreateRole(string name, string description)
        {
            if (string.IsNullOrWhiteSpace(name)) return BadRequest();

            var role = new Role { Name = name, Description = description };
            _db.Roles.Add(role);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(ManageRoles));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateRole(int id, string name, string description)
        {
            TempData["Error"] = "Role editing is temporarily disabled because existing role records must remain immutable.";
            return RedirectToAction(nameof(ManageRoles));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteRole(int id)
        {
            TempData["Error"] = "Role deletion is disabled. Existing roles and their permission records are preserved.";
            return RedirectToAction(nameof(ManageRoles));
        }

        // Permission Management
        public async Task<IActionResult> ManagePermissions(string? selectedRole = null)
        {
            var roles = await _db.Roles.Select(r => r.Name).ToListAsync();
            if (!roles.Any())
            {
                // Ensure defaults exist
                var defaults = new[] {
                    new Role { Name = "Admin", Description = "Full system access" },
                    new Role { Name = "Agent", Description = "Manage tickets and assets" },
                    new Role { Name = "Technical", Description = "Technical support and infrastructure" },
                    new Role { Name = "Team Leader", Description = "Department and team leadership" },
                    new Role { Name = "Member", Description = "Organizational representative" },
                    new Role { Name = "User", Description = "Standard requester access" }
                };
                _db.Roles.AddRange(defaults);
                await _db.SaveChangesAsync();
                roles = await _db.Roles.Select(r => r.Name).ToListAsync();
            }

            var requiredRoles = new Dictionary<string, string>
            {
                { "Admin", "Full system access" },
                { "Agent", "Manage tickets and assets" },
                { "Technical", "Technical support and infrastructure" },
                { "Team Leader", "Department and team leadership" },
                { "Member", "Organizational representative" },
                { "User", "Standard requester access" }
            };

            var missingRoles = requiredRoles
                .Where(r => !roles.Contains(r.Key))
                .Select(r => new Role { Name = r.Key, Description = r.Value })
                .ToList();

            if (missingRoles.Any())
            {
                _db.Roles.AddRange(missingRoles);
                await _db.SaveChangesAsync();
                roles = await _db.Roles.Select(r => r.Name).ToListAsync();
            }

            selectedRole ??= roles.First();

            var permissions = await _db.RolePermissions.ToListAsync();
            
            var features = ServiceCore.Constants.Permissions.All;

            bool changed = false;
            foreach (var feature in features)
            {
                if (!permissions.Any(p => p.FeatureKey == feature && p.RoleName == selectedRole))
                {
                    _db.RolePermissions.Add(new RolePermission
                    {
                        FeatureKey = feature,
                        RoleName = selectedRole,
                        IsAllowed = (selectedRole == "Admin")
                    });
                    changed = true;
                }
            }

            if (changed)
            {
                await _db.SaveChangesAsync();
                permissions = await _db.RolePermissions.ToListAsync();
            }

            var history = AppendOnlyHistoryEnabled
                ? await _db.RolePermissionHistory.AsNoTracking()
                    .Where(h => h.RoleName == selectedRole)
                    .OrderByDescending(h => h.Id)
                    .ToListAsync()
                : new List<RolePermissionHistory>();
            var latestHistory = history
                .GroupBy(h => h.FeatureKey)
                .ToDictionary(g => g.Key, g => g.First().IsAllowed);
            var displayedPermissions = permissions
                .Where(p => p.RoleName == selectedRole)
                .Select(p => new RolePermission
                {
                    Id = p.Id,
                    RoleName = p.RoleName,
                    FeatureKey = p.FeatureKey,
                    IsAllowed = latestHistory.TryGetValue(p.FeatureKey, out var allowed) ? allowed : p.IsAllowed,
                    RoleId = p.RoleId,
                    PermissionId = p.PermissionId
                })
                .ToList();

            ViewBag.Roles = roles;
            ViewBag.SelectedRole = selectedRole;
            ViewBag.AppendOnlyHistoryEnabled = AppendOnlyHistoryEnabled;
            ViewBag.Features = features;
            ViewBag.FeatureLabels = new Dictionary<string, string>
            {
                { ServiceCore.Constants.Permissions.Reports_View, "System Reports" },
                { ServiceCore.Constants.Permissions.Reports_ProjectTeamPerformance, "Team Performance" },
                { ServiceCore.Constants.Permissions.Reports_TeamPerformance, "Team Performance Report" },
                { ServiceCore.Constants.Permissions.Assets_Export, "Export Assets to Excel/CSV" }
            };
            return View(displayedPermissions);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteRolePermissions(string role)
        {
            TempData["Error"] = "Deleting role permissions is disabled. Use the append-only permission history instead.";
            return RedirectToAction(nameof(ManagePermissions), new { selectedRole = role });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateBulkPermissions(string role, [FromBody] Dictionary<string, bool> permissions)
        {
            if (string.IsNullOrEmpty(role) || permissions == null)
                return Json(new { success = false, message = "Invalid data" });
            if (!AppendOnlyHistoryEnabled)
                return Json(new { success = false, message = "Append-only permission history is not enabled until its reviewed schema is deployed." });

            if (!await _db.Roles.AnyAsync(r => r.Name == role))
                return Json(new { success = false, message = "Role not found" });

            var existingPerms = await _db.RolePermissions
                .AsNoTracking()
                .Where(p => p.RoleName == role)
                .ToListAsync();
            var existingHistory = await _db.RolePermissionHistory
                .AsNoTracking()
                .Where(h => h.RoleName == role)
                .OrderByDescending(h => h.Id)
                .ToListAsync();
            var latestHistory = existingHistory
                .GroupBy(h => h.FeatureKey)
                .ToDictionary(g => g.Key, g => g.First().IsAllowed);
            var actorId = CurrentUserId();
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

            foreach (var pair in permissions)
            {
                if (!ServiceCore.Constants.Permissions.All.Contains(pair.Key))
                    continue;

                var current = latestHistory.TryGetValue(pair.Key, out var historical)
                    ? historical
                    : existingPerms.FirstOrDefault(p => p.FeatureKey == pair.Key)?.IsAllowed ?? false;
                if (current == pair.Value)
                    continue;

                _db.RolePermissionHistory.Add(new RolePermissionHistory
                {
                    RoleName = role,
                    FeatureKey = pair.Key,
                    IsAllowed = pair.Value,
                    ChangeType = pair.Value ? "Granted" : "Revoked",
                    Reason = "Administrative permission change",
                    ActorUserId = actorId,
                    IpAddress = ipAddress,
                    CreatedAt = ServiceCore.Helpers.CairoTime.Now
                });
                latestHistory[pair.Key] = pair.Value;
            }

            await _db.SaveChangesAsync();

            // Log activity
            var currentUserIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(currentUserIdStr, out int currentUserIdInt);

            _db.ActivityLogs.Add(new ActivityLog
            {
                Action = "Updated Permissions",
                Description = $"Permissions for role '{role}' were updated.",
                UserId = currentUserIdInt != 0 ? currentUserIdInt : null
            });
            await _db.SaveChangesAsync(); // Save log

            return Json(new { success = true });
        }

        [HttpGet]
        public async Task<IActionResult> CompanyMapping()
        {
            if (!AppendOnlyHistoryEnabled)
            {
                TempData["Error"] = "Company mapping history is not enabled until its reviewed schema is deployed.";
                return View(new CompanyMappingViewModel());
            }
            return View(await BuildCompanyMappingModelAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MapDepartment(int departmentId, int? companyId, string? reason)
        {
            if (!AppendOnlyHistoryEnabled) return BadRequest("Append-only mapping history is not enabled.");
            var department = await _db.Departments.FindAsync(departmentId);
            if (department == null) return NotFound();
            if (companyId.HasValue && !await _db.Companies.AnyAsync(c => c.Id == companyId.Value && c.IsActive)) return BadRequest("Invalid company.");

            var previousCompanyId = await GetEffectiveDepartmentCompanyIdAsync(departmentId);
            _db.CompanyDepartmentMappingHistory.Add(new CompanyDepartmentMappingHistory
            {
                DepartmentId = departmentId,
                CompanyId = companyId,
                PreviousCompanyId = previousCompanyId,
                MappingStatus = companyId.HasValue ? "Assigned" : "Unassigned",
                Confidence = companyId.HasValue ? "Approved" : "None",
                Reason = string.IsNullOrWhiteSpace(reason) ? "Administrative mapping decision" : reason.Trim(),
                CreatedAt = ServiceCore.Helpers.CairoTime.Now,
                ActorUserId = CurrentUserId(),
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
            });
            await AddMappingAuditAsync("Department", departmentId.ToString(), companyId, "DecisionRecorded", previousCompanyId?.ToString() ?? "Unassigned", companyId?.ToString() ?? "Unassigned");
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Department '{department.Name}' mapping updated.";
            return RedirectToAction(nameof(CompanyMapping));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MapLocation(int locationId, int? companyId, string? reason)
        {
            if (!AppendOnlyHistoryEnabled) return BadRequest("Append-only mapping history is not enabled.");
            var location = await _db.Locations.FindAsync(locationId);
            if (location == null) return NotFound();
            if (companyId.HasValue && !await _db.Companies.AnyAsync(c => c.Id == companyId.Value && c.IsActive)) return BadRequest("Invalid company.");

            var previousCompanyId = await GetEffectiveLocationCompanyIdAsync(locationId);
            _db.CompanyLocationMappingHistory.Add(new CompanyLocationMappingHistory
            {
                LocationId = locationId,
                CompanyId = companyId,
                PreviousCompanyId = previousCompanyId,
                MappingStatus = companyId.HasValue ? "Assigned" : "Unassigned",
                Confidence = companyId.HasValue ? "Approved" : "None",
                Reason = string.IsNullOrWhiteSpace(reason) ? "Administrative mapping decision" : reason.Trim(),
                CreatedAt = ServiceCore.Helpers.CairoTime.Now,
                ActorUserId = CurrentUserId(),
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
            });
            await AddMappingAuditAsync("Location", locationId.ToString(), companyId, "DecisionRecorded", previousCompanyId?.ToString() ?? "Unassigned", companyId?.ToString() ?? "Unassigned");
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Location '{location.Name}' mapping updated.";
            return RedirectToAction(nameof(CompanyMapping));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MapUserCompanies(int userId, int[]? companyIds, string? reason)
        {
            if (!AppendOnlyHistoryEnabled) return BadRequest("Append-only membership history is not enabled.");
            var user = await _db.Users.FindAsync(userId);
            if (user == null) return NotFound();
            var selected = (companyIds ?? Array.Empty<int>()).Distinct().ToArray();
            var validIds = await _db.Companies.Where(c => c.IsActive && selected.Contains(c.Id)).Select(c => c.Id).ToListAsync();
            if (validIds.Count != selected.Length) return BadRequest("One or more companies are invalid.");

            var current = await GetEffectiveMembershipsAsync(userId);
            var currentByCompany = current.ToDictionary(m => m.CompanyId);
            var selectedSet = validIds.ToHashSet();
            var actorId = CurrentUserId();
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            var decisionReason = string.IsNullOrWhiteSpace(reason) ? "Administrative membership decision" : reason.Trim();

            for (var i = 0; i < validIds.Count; i++)
            {
                var companyId = validIds[i];
                var desiredPrimary = i == 0;
                if (currentByCompany.TryGetValue(companyId, out var existing)
                    && existing.IsPrimary == desiredPrimary
                    && existing.IsApproved)
                    continue;

                _db.UserCompanyMembershipEvents.Add(new UserCompanyMembershipEvent
                {
                    UserId = userId,
                    CompanyId = companyId,
                    EventType = "Granted",
                    IsPrimary = desiredPrimary,
                    IsApproved = true,
                    MappingStatus = "Assigned",
                    Confidence = "Approved",
                    Reason = decisionReason,
                    CreatedAt = ServiceCore.Helpers.CairoTime.Now,
                    ActorUserId = actorId,
                    IpAddress = ipAddress
                });
            }

            foreach (var existing in current.Where(m => !selectedSet.Contains(m.CompanyId)))
            {
                _db.UserCompanyMembershipEvents.Add(new UserCompanyMembershipEvent
                {
                    UserId = userId,
                    CompanyId = existing.CompanyId,
                    EventType = "Revoked",
                    IsPrimary = false,
                    IsApproved = false,
                    MappingStatus = "Revoked",
                    Confidence = "Reviewed",
                    Reason = decisionReason,
                    CreatedAt = ServiceCore.Helpers.CairoTime.Now,
                    ActorUserId = actorId,
                    IpAddress = ipAddress
                });
            }

            await AddMappingAuditAsync("User", userId.ToString(), validIds.FirstOrDefault(), "DecisionRecorded", string.Join(',', current.Select(m => m.CompanyId)), string.Join(',', validIds));
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Company membership updated for '{user.Name}'.";
            return RedirectToAction(nameof(CompanyMapping));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MapProject(int projectId, int? companyId, string? reason)
        {
            if (!AppendOnlyHistoryEnabled) return BadRequest("Append-only mapping history is not enabled.");
            var project = await _db.Projects.FindAsync(projectId);
            if (project == null) return NotFound();
            if (companyId.HasValue && !await _db.Companies.AnyAsync(c => c.Id == companyId.Value && c.IsActive)) return BadRequest("Invalid company.");

            var previousCompanyId = await GetEffectiveProjectCompanyIdAsync(projectId, project.CompanyId);
            _db.ProjectCompanyMappingHistory.Add(new ProjectCompanyMappingHistory
            {
                ProjectId = projectId,
                CompanyId = companyId,
                PreviousCompanyId = previousCompanyId,
                MappingStatus = companyId.HasValue ? "Assigned" : "Unassigned",
                Confidence = companyId.HasValue ? "Approved" : "None",
                Reason = string.IsNullOrWhiteSpace(reason) ? "Administrative mapping decision" : reason.Trim(),
                CreatedAt = ServiceCore.Helpers.CairoTime.Now,
                ActorUserId = CurrentUserId(),
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
            });
            await AddMappingAuditAsync("Project", projectId.ToString(), companyId, "DecisionRecorded", previousCompanyId?.ToString() ?? "Unassigned", companyId?.ToString() ?? "Unassigned");
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Project '{project.Name}' mapping updated.";
            return RedirectToAction(nameof(CompanyMapping));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ValidateCompanyMappings()
        {
            if (!AppendOnlyHistoryEnabled)
                return BadRequest("Company mapping validation is not enabled until its reviewed schema is deployed.");

            var model = await BuildCompanyMappingModelAsync();
            var state = await _db.CompanyAccessControlStates.FindAsync(1);
            if (state == null)
            {
                state = new CompanyAccessControlState { Id = 1 };
                _db.CompanyAccessControlStates.Add(state);
            }
            state.LastValidatedAt = ServiceCore.Helpers.CairoTime.Now;
            state.LastValidationSummary = string.Join("\n", model.Validation.Issues);
            await _db.SaveChangesAsync();
            TempData[model.Validation.CanActivate ? "Success" : "Error"] = model.Validation.CanActivate
                ? "Company mappings are valid. Enforcement remains disabled until explicitly activated."
                : $"Validation found {model.Validation.Issues.Count} unresolved issue(s).";
            return RedirectToAction(nameof(CompanyMapping));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActivateCompanyIsolation()
        {
            TempData["Error"] = "Company isolation activation is disabled during Phase 2.2 remediation.";
            return RedirectToAction(nameof(CompanyMapping));

#pragma warning disable CS0162 // Retained for the separately approved Phase 3 implementation.
            var model = await BuildCompanyMappingModelAsync();
            if (!model.Validation.CanActivate)
            {
                TempData["Error"] = "Company isolation was not activated because unresolved mappings remain.";
                return RedirectToAction(nameof(CompanyMapping));
            }
            var state = await _db.CompanyAccessControlStates.FindAsync(1);
            if (state == null)
            {
                state = new CompanyAccessControlState { Id = 1 };
                _db.CompanyAccessControlStates.Add(state);
            }
            state.IsEnforcementEnabled = true;
            state.ActivatedAt = ServiceCore.Helpers.CairoTime.Now;
            state.ActivatedByUserId = CurrentUserId();
            state.LastValidatedAt = ServiceCore.Helpers.CairoTime.Now;
            state.LastValidationSummary = "Validated and activated.";
            await AddMappingAuditAsync("CompanyAccess", "1", null, "Activated", "Disabled", "Enabled");
            await _db.SaveChangesAsync();
            TempData["Success"] = "Company isolation activated.";
            return RedirectToAction(nameof(CompanyMapping));
#pragma warning restore CS0162
        }

        private int? CurrentUserId()
        {
            var value = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(value, out var id) && id > 0 ? id : null;
        }

        private async Task AddMappingAuditAsync(string entityType, string entityId, int? companyId, string action, string? previous, string? current)
        {
            _db.CompanyMappingAudits.Add(new CompanyMappingAudit
            {
                EntityType = entityType,
                EntityId = entityId,
                CompanyId = companyId,
                Action = action,
                PreviousValue = previous,
                NewValue = current,
                UserId = CurrentUserId(),
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = ServiceCore.Helpers.CairoTime.Now
            });
        }

        private async Task<int?> GetEffectiveDepartmentCompanyIdAsync(int departmentId)
        {
            if (!AppendOnlyHistoryEnabled)
                return await _db.CompanyDepartmentMappings.AsNoTracking()
                    .Where(m => m.DepartmentId == departmentId)
                    .Select(m => m.CompanyId)
                    .FirstOrDefaultAsync();

            var history = await _db.CompanyDepartmentMappingHistory.AsNoTracking()
                .Where(h => h.DepartmentId == departmentId)
                .OrderByDescending(h => h.Id)
                .FirstOrDefaultAsync();
            if (history != null)
                return history.CompanyId;

            return await _db.CompanyDepartmentMappings.AsNoTracking()
                .Where(m => m.DepartmentId == departmentId)
                .Select(m => m.CompanyId)
                .FirstOrDefaultAsync();
        }

        private async Task<int?> GetEffectiveLocationCompanyIdAsync(int locationId)
        {
            if (!AppendOnlyHistoryEnabled)
                return await _db.CompanyLocationMappings.AsNoTracking()
                    .Where(m => m.LocationId == locationId)
                    .Select(m => m.CompanyId)
                    .FirstOrDefaultAsync();

            var history = await _db.CompanyLocationMappingHistory.AsNoTracking()
                .Where(h => h.LocationId == locationId)
                .OrderByDescending(h => h.Id)
                .FirstOrDefaultAsync();
            if (history != null)
                return history.CompanyId;

            return await _db.CompanyLocationMappings.AsNoTracking()
                .Where(m => m.LocationId == locationId)
                .Select(m => m.CompanyId)
                .FirstOrDefaultAsync();
        }

        private async Task<int?> GetEffectiveProjectCompanyIdAsync(int projectId, int? legacyCompanyId)
        {
            if (!AppendOnlyHistoryEnabled)
                return legacyCompanyId;

            var history = await _db.ProjectCompanyMappingHistory.AsNoTracking()
                .Where(h => h.ProjectId == projectId)
                .OrderByDescending(h => h.Id)
                .FirstOrDefaultAsync();
            return history == null ? legacyCompanyId : history.CompanyId;
        }

        private async Task<List<EffectiveMembership>> GetEffectiveMembershipsAsync(int? userId = null)
        {
            var legacyQuery = _db.UserCompanyMemberships.AsNoTracking();
            IQueryable<UserCompanyMembershipEvent> eventQuery = _db.UserCompanyMembershipEvents.AsNoTracking();
            if (userId.HasValue)
            {
                legacyQuery = legacyQuery.Where(m => m.UserId == userId.Value);
                eventQuery = eventQuery.Where(e => e.UserId == userId.Value);
            }

            var states = new Dictionary<(int UserId, int CompanyId), EffectiveMembership>();
            foreach (var membership in await legacyQuery.ToListAsync())
            {
                states[(membership.UserId, membership.CompanyId)] = new EffectiveMembership(
                    membership.UserId, membership.CompanyId, membership.IsPrimary, membership.IsApproved);
            }

            if (AppendOnlyHistoryEnabled)
            {
                foreach (var decision in await eventQuery.OrderBy(e => e.Id).ToListAsync())
                {
                    states[(decision.UserId, decision.CompanyId)] = new EffectiveMembership(
                        decision.UserId,
                        decision.CompanyId,
                        decision.IsPrimary,
                        decision.IsApproved && !string.Equals(decision.EventType, "Revoked", StringComparison.OrdinalIgnoreCase));
                }
            }

            return states.Values.Where(s => s.IsApproved).OrderBy(s => s.UserId).ThenBy(s => s.CompanyId).ToList();
        }

        private sealed record EffectiveMembership(int UserId, int CompanyId, bool IsPrimary, bool IsApproved);

        private async Task<CompanyMappingViewModel> BuildCompanyMappingModelAsync()
        {
            var model = new CompanyMappingViewModel
            {
                Companies = await _db.Companies.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync()
            };
            var departments = await _db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync();
            var locations = await _db.Locations.AsNoTracking().OrderBy(l => l.Name).ToListAsync();
            var users = await _db.Users.AsNoTracking().Where(u => u.IsActive).Include(u => u.Location).OrderBy(u => u.Name).ToListAsync();
            var projects = await _db.Projects.AsNoTracking().Include(p => p.Location).Include(p => p.Company).Include(p => p.Creator).Include(p => p.Tasks).OrderBy(p => p.Name).ToListAsync();
            var departmentMappings = await _db.CompanyDepartmentMappings.AsNoTracking().Include(m => m.Company).Include(m => m.SuggestedCompany).ToDictionaryAsync(m => m.DepartmentId);
            var locationMappings = await _db.CompanyLocationMappings.AsNoTracking().Include(m => m.Company).Include(m => m.SuggestedCompany).ToDictionaryAsync(m => m.LocationId);
            var departmentHistory = AppendOnlyHistoryEnabled
                ? (await _db.CompanyDepartmentMappingHistory.AsNoTracking().OrderBy(h => h.Id).ToListAsync())
                    .GroupBy(h => h.DepartmentId).ToDictionary(g => g.Key, g => g.Last())
                : new Dictionary<int, CompanyDepartmentMappingHistory>();
            var locationHistory = AppendOnlyHistoryEnabled
                ? (await _db.CompanyLocationMappingHistory.AsNoTracking().OrderBy(h => h.Id).ToListAsync())
                    .GroupBy(h => h.LocationId).ToDictionary(g => g.Key, g => g.Last())
                : new Dictionary<int, CompanyLocationMappingHistory>();
            var projectHistory = AppendOnlyHistoryEnabled
                ? (await _db.ProjectCompanyMappingHistory.AsNoTracking().OrderBy(h => h.Id).ToListAsync())
                    .GroupBy(h => h.ProjectId).ToDictionary(g => g.Key, g => g.Last())
                : new Dictionary<int, ProjectCompanyMappingHistory>();
            var memberships = await GetEffectiveMembershipsAsync();
            var departmentLocations = users.Where(u => u.Location != null).GroupBy(u => u.Department ?? "").ToDictionary(g => g.Key, g => string.Join(", ", g.Select(u => u.Location!.Name).Distinct()));
            var departmentEmployees = users.GroupBy(u => u.Department ?? "").ToDictionary(g => g.Key, g => g.Count());
            var departmentProjects = projects.GroupBy(p => p.Creator?.Department ?? "").ToDictionary(g => g.Key, g => g.Count());
            var locationEmployees = users.Where(u => u.LocationId.HasValue).GroupBy(u => u.LocationId!.Value).ToDictionary(g => g.Key, g => g.Count());
            var locationProjects = projects.Where(p => p.LocationId.HasValue).GroupBy(p => p.LocationId!.Value).ToDictionary(g => g.Key, g => g.Count());

            foreach (var department in departments)
            {
                departmentMappings.TryGetValue(department.Id, out var mapping);
                var hasHistory = departmentHistory.TryGetValue(department.Id, out var history);
                var effectiveCompanyId = hasHistory ? history!.CompanyId : mapping?.CompanyId;
                var suggestion = SuggestCompany(department.Name, model.Companies);
                model.Departments.Add(new CompanyDepartmentMappingRow
                {
                    DepartmentId = department.Id, Name = department.Name,
                    CurrentLocations = departmentLocations.GetValueOrDefault(department.Name, "None"),
                    EmployeeCount = departmentEmployees.GetValueOrDefault(department.Name),
                    ProjectCount = departmentProjects.GetValueOrDefault(department.Name),
                    SuggestedCompanyId = mapping?.SuggestedCompanyId ?? suggestion?.Id,
                    SuggestedCompany = mapping?.SuggestedCompany?.Name ?? suggestion?.Name ?? "None",
                    CompanyId = effectiveCompanyId,
                    AssignedCompany = model.Companies.FirstOrDefault(c => c.Id == effectiveCompanyId)?.Name ?? "Unassigned",
                    Status = effectiveCompanyId.HasValue ? "Assigned" : "Unassigned",
                    Confidence = hasHistory ? history!.Confidence : mapping?.Confidence ?? (suggestion == null ? "None" : "Low")
                });
            }
            foreach (var location in locations)
            {
                locationMappings.TryGetValue(location.Id, out var mapping);
                var hasHistory = locationHistory.TryGetValue(location.Id, out var history);
                var effectiveCompanyId = hasHistory ? history!.CompanyId : mapping?.CompanyId;
                var suggestion = SuggestCompany(location.Name, model.Companies);
                model.Locations.Add(new CompanyLocationMappingRow
                {
                    LocationId = location.Id, Name = location.Name,
                    EmployeeCount = locationEmployees.GetValueOrDefault(location.Id), ProjectCount = locationProjects.GetValueOrDefault(location.Id),
                    SuggestedCompanyId = mapping?.SuggestedCompanyId ?? suggestion?.Id,
                    SuggestedCompany = mapping?.SuggestedCompany?.Name ?? suggestion?.Name ?? "None",
                    CompanyId = effectiveCompanyId,
                    AssignedCompany = model.Companies.FirstOrDefault(c => c.Id == effectiveCompanyId)?.Name ?? "Unassigned",
                    Status = effectiveCompanyId.HasValue ? "Assigned" : "Unassigned",
                    Confidence = hasHistory ? history!.Confidence : mapping?.Confidence ?? (suggestion == null ? "None" : "Low")
                });
            }
            foreach (var user in users)
            {
                var assigned = memberships.Where(m => m.UserId == user.Id).ToList();
                model.Users.Add(new CompanyUserMappingRow
                {
                    UserId = user.Id, Name = user.Name, Role = user.Role ?? "User", Department = user.Department ?? "Unassigned",
                    Location = user.Location?.Name ?? "Unassigned", CompanyIds = assigned.Select(m => m.CompanyId).ToList(),
                    AssignedCompanies = assigned.Count == 0 ? "Unassigned" : string.Join(", ", assigned.Select(m => model.Companies.FirstOrDefault(c => c.Id == m.CompanyId)?.Name ?? $"Company #{m.CompanyId}")),
                    Status = assigned.Count == 0 ? "Unassigned" : "Approved"
                });
            }
            foreach (var project in projects)
            {
                var hasHistory = projectHistory.TryGetValue(project.Id, out var history);
                var effectiveCompanyId = hasHistory ? history!.CompanyId : project.CompanyId;
                model.Projects.Add(new CompanyProjectMappingRow
                {
                    ProjectId = project.Id, Name = project.Name ?? "Unnamed", Location = project.Location?.Name ?? "Unassigned",
                    Creator = project.Creator?.Name ?? "Unknown", TaskCount = project.Tasks.Count, CompanyId = effectiveCompanyId,
                    AssignedCompany = model.Companies.FirstOrDefault(c => c.Id == effectiveCompanyId)?.Name ?? "Unassigned",
                    Status = effectiveCompanyId.HasValue ? "Assigned" : "Unassigned"
                });
            }
            var state = await _db.CompanyAccessControlStates.AsNoTracking().FirstOrDefaultAsync(s => s.Id == 1);
            model.IsEnforcementEnabled = state?.IsEnforcementEnabled == true;
            model.Audits = await _db.CompanyMappingAudits.AsNoTracking().Include(a => a.Company).OrderByDescending(a => a.CreatedAt).Take(100).ToListAsync();
            model.Validation = BuildValidation(model, users.Count, projects.Sum(p => p.Tasks.Count));
            return model;
        }

        private static Company? SuggestCompany(string value, List<Company> companies)
        {
            var normalized = value.Trim();
            return companies.FirstOrDefault(c => normalized.Contains(c.Name, StringComparison.OrdinalIgnoreCase) || normalized.Contains(c.Code, StringComparison.OrdinalIgnoreCase));
        }

        private static CompanyMappingValidation BuildValidation(CompanyMappingViewModel model, int totalEmployees, int tasksAffected)
        {
            var result = new CompanyMappingValidation
            {
                TotalEmployees = totalEmployees, MappedEmployees = model.Users.Count(u => u.Status == "Approved"),
                TotalDepartments = model.Departments.Count, MappedDepartments = model.Departments.Count(d => d.CompanyId.HasValue),
                TotalLocations = model.Locations.Count, MappedLocations = model.Locations.Count(l => l.CompanyId.HasValue),
                TotalProjects = model.Projects.Count, MappedProjects = model.Projects.Count(p => p.CompanyId.HasValue), TasksAffected = tasksAffected
            };
            result.UnmappedEmployees = result.TotalEmployees - result.MappedEmployees;
            result.UnmappedDepartments = result.TotalDepartments - result.MappedDepartments;
            result.UnmappedLocations = result.TotalLocations - result.MappedLocations;
            result.UnmappedProjects = result.TotalProjects - result.MappedProjects;
            if (result.UnmappedEmployees > 0) result.Issues.Add($"{result.UnmappedEmployees} active employee(s) have no approved company membership.");
            if (result.UnmappedDepartments > 0) result.Issues.Add($"{result.UnmappedDepartments} department(s) are not mapped.");
            if (result.UnmappedLocations > 0) result.Issues.Add($"{result.UnmappedLocations} location(s) are not mapped.");
            if (result.UnmappedProjects > 0) result.Issues.Add($"{result.UnmappedProjects} project(s) are not mapped.");
            return result;
        }

        // Solution Topics Management
        public async Task<IActionResult> ManageTopics()
        {
            var topics = await _db.SolutionTopics
                .Include(t => t.Parent)
                .OrderBy(t => t.Name)
                .ToListAsync();

            // Seed default topics if empty
            if (!topics.Any())
            {
                var defaults = new[]
                {
                    new SolutionTopic { Name = "General", Description = "General solutions and guides" },
                    new SolutionTopic { Name = "Hardware", Description = "Hardware-related issues" },
                    new SolutionTopic { Name = "Software", Description = "Software and application issues" },
                    new SolutionTopic { Name = "Network", Description = "Network and connectivity problems" },
                    new SolutionTopic { Name = "Printers", Description = "Printer setup and troubleshooting" },
                    new SolutionTopic { Name = "Email", Description = "Email configuration and issues" },
                    new SolutionTopic { Name = "Security", Description = "Security and access control" },
                    new SolutionTopic { Name = "Operating System", Description = "OS-specific solutions" }
                };
                _db.SolutionTopics.AddRange(defaults);
                await _db.SaveChangesAsync();
                topics = await _db.SolutionTopics.ToListAsync();
            }

            return View(topics);
        }

        [HttpPost]
        public async Task<IActionResult> UpsertTopic(int? id, string name, string? description, int? parentId)
        {
            if (string.IsNullOrWhiteSpace(name))
                return Json(new { success = false, message = "Name is required" });

            if (id.HasValue && id > 0)
            {
                var topic = await _db.SolutionTopics.FindAsync(id);
                if (topic != null)
                {
                    topic.Name = name;
                    topic.Description = description;
                    topic.ParentId = parentId;
                }
            }
            else
            {
                _db.SolutionTopics.Add(new SolutionTopic
                {
                    Name = name,
                    Description = description,
                    ParentId = parentId
                });
            }

            await _db.SaveChangesAsync();
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteTopic(int id)
        {
            var topic = await _db.SolutionTopics.FindAsync(id);
            if (topic == null)
                return Json(new { success = false, message = "Topic not found" });

            // Check if topic has solutions
            var hasSolutions = await _db.Solutions.AnyAsync(s => s.TopicId == id);
            if (hasSolutions)
                return Json(new { success = false, message = "Cannot delete topic with existing solutions" });

            _db.SolutionTopics.Remove(topic);
            await _db.SaveChangesAsync();
            return Json(new { success = true });
        }

        [HttpPost]
        public IActionResult Edit(User user)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Roles = _db.Roles.Select(r => r.Name).ToArray();
                ViewBag.Departments = _db.Departments.Select(d => d.Name).ToList();
                return View(user);
            }

            var existing = _db.Users.Find(user.Id);
            if (existing == null) return NotFound();

            // Update only editable fields
            existing.Name = user.Name;
            existing.Email = user.Email;
            existing.Role = user.Role;
            existing.Department = user.Department;
            existing.PhoneNumber = user.PhoneNumber;
            existing.IsActive = user.IsActive;

            // Do NOT touch: PasswordHash, SecurityStamp, InvitationToken, etc.

            _db.SaveChanges();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult ChangePassword(int id, string newPassword)
        {
            var user = _db.Users.FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                ModelState.AddModelError("", "Password cannot be empty");
                return View(user);
            }

            // Use ASP.NET Core Identity hasher so stored hash is in Identity format (AQAAAA...)
            user.PasswordHash = _passwordHasher.HashPassword(user, newPassword);

            // Do not change SecurityStamp here unless you want to force sign-out for existing sessions.
            _db.SaveChanges();

            TempData["Success"] = $"Password for {user.Name} updated successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
