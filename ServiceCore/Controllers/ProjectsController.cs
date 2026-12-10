using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;
using ServiceCore.Helpers;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class ProjectsController : Controller
    {
        private readonly ServiceCoreDbContext _context;
        private readonly ServiceCore.Services.IPermissionService _permissionService;
        private readonly ServiceCore.Services.IUserSelectionService _userSelectionService;
        private readonly ServiceCore.Services.IEmailService _emailService;
        private readonly ServiceCore.Services.IAccessScopeService _accessScopeService;

        public ProjectsController(ServiceCoreDbContext context, ServiceCore.Services.IPermissionService permissionService, ServiceCore.Services.IUserSelectionService userSelectionService, ServiceCore.Services.IEmailService emailService, ServiceCore.Services.IAccessScopeService accessScopeService)
        {
            _context = context;
            _permissionService = permissionService;
            _userSelectionService = userSelectionService;
            _emailService = emailService;
            _accessScopeService = accessScopeService;
        }

        // GET: Projects
        public async Task<IActionResult> Index(int? locationId, int page = 1, int pageSize = 20)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var currentUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);

            // Cookie/Session-based Location Override
            int? userLocationId = null;
            var sessionLocationId = HttpContext.GetActiveLocationId();
            bool isMultiLocationRole = role.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                || role.Equals("Administrator", StringComparison.OrdinalIgnoreCase)
                || role.Equals("Manager", StringComparison.OrdinalIgnoreCase)
                || role.Equals("Team Leader", StringComparison.OrdinalIgnoreCase)
                || role.Equals("Marketing Specialist", StringComparison.OrdinalIgnoreCase)
                || role.Equals("Creative Art Director", StringComparison.OrdinalIgnoreCase);

            var canFilterLocations = isMultiLocationRole
                || role.Equals("Agent", StringComparison.OrdinalIgnoreCase)
                || role.Equals("Technical", StringComparison.OrdinalIgnoreCase)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Locations_View);

            bool canViewAllLocations = isMultiLocationRole
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Locations_View);

            if (locationId.HasValue && locationId.Value > 0 && canFilterLocations)
            {
                userLocationId = locationId.Value;
                HttpContext.SetActiveLocationId(locationId.Value);
            }
            else if (locationId.HasValue && locationId.Value == -1 && canViewAllLocations)
            {
                userLocationId = null;
                HttpContext.SetActiveLocationId(-1);
            }
            else if (sessionLocationId.HasValue && canFilterLocations)
            {
                if (sessionLocationId.Value != -1)
                {
                    userLocationId = sessionLocationId.Value;
                }
            }
            else if (!canViewAllLocations && !string.IsNullOrEmpty(role))
            {
                userLocationId = currentUser?.LocationId;
            }

            var query = _context.Projects
                .AsNoTracking()
                .AsSplitQuery()
                .Include(p => p.Creator)
                .Include(p => p.Owner)
                .Include(p => p.TeamMembers)
                .Include(p => p.FollowUpMembers)
                .Include(p => p.ExecutiveMembers)
                .AsQueryable();

            bool isSuperAdmin = role == "Admin";
            bool viewOnlyAssigned = !isSuperAdmin && await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_ViewOnlyAssigned);
            bool isTeamLeader = role == "Team Leader";
            bool canViewAll = role == "Admin" || role == "Administrator" || role == "Manager";

            if (isTeamLeader && !string.IsNullOrWhiteSpace(currentUser?.Department))
            {
                var department = currentUser.Department.Trim();
                query = query.Where(p =>
                    p.Owner!.Department == department ||
                    p.TeamLead!.Department == department ||
                    p.Creator!.Department == department ||
                    p.TeamMembers.Any(tm => tm.Department == department) ||
                    p.FollowUpMembers.Any(fm => fm.Department == department) ||
                    p.ExecutiveMembers.Any(em => em.Department == department));
            }
            else if (viewOnlyAssigned || !canViewAll)
            {
                query = query.Where(p => 
                    p.OwnerId == userId || 
                    p.TeamLeadId == userId || 
                    p.CreatorId == userId ||
                    p.TeamMembers.Any(tm => tm.Id == userId) ||
                    p.FollowUpMembers.Any(fm => fm.Id == userId) ||
                    p.ExecutiveMembers.Any(em => em.Id == userId));
            }

            if (userLocationId.HasValue)
            {
                query = query.Where(p => p.LocationId == userLocationId.Value);
            }

            int totalCount = await query.CountAsync();
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);

            var projectsList = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var projectIds = projectsList.Select(p => p.Id).ToList();
            var taskCountsRaw = await _context.ProjectTasks
                .AsNoTracking()
                .Where(t => projectIds.Contains(t.ProjectId))
                .GroupBy(t => t.ProjectId)
                .Select(g => new { ProjectId = g.Key, Total = g.Count(), Done = g.Count(t => t.Status == "Done") })
                .ToListAsync();

            var taskCountsDict = taskCountsRaw.ToDictionary(x => x.ProjectId, x => (x.Total, x.Done));
            int totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

            ViewBag.TaskCounts = taskCountsDict;
            ViewBag.PageNumber = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalCount = totalCount;
            ViewBag.HasPreviousPage = page > 1;
            ViewBag.HasNextPage = page < totalPages;
            ViewBag.Locations = await _context.Locations.AsNoTracking().OrderBy(l => l.Name).ToListAsync();
            ViewBag.SelectedLocationId = userLocationId;
            ViewBag.CanViewAllLocations = canViewAllLocations;
            return View(projectsList);
        }

        // GET: Projects/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            int projectId = id.Value;

            var project = await _context.Projects
                .AsNoTracking()
                .AsSplitQuery()
                .Include(p => p.Creator)
                .Include(p => p.Owner)
                .Include(p => p.TeamLead)
                .Include(p => p.TeamMembers)
                .Include(p => p.FollowUpMembers)
                .Include(p => p.ExecutiveMembers)
                .Include(p => p.Tasks).ThenInclude(t => t.Assignee)
                .Include(p => p.Tasks).ThenInclude(t => t.Assignees)
                .Include(p => p.Tasks).ThenInclude(t => t.FollowUpMembers)
                .Include(p => p.Tasks).ThenInclude(t => t.ExecutiveMembers)
                .Include(p => p.Milestones)
                .FirstOrDefaultAsync(m => m.Id == projectId);

            if (project == null) return NotFound();

            if (!ProjectHasAccess(project)) return Forbid();

            if (User.IsInRole("Admin"))
            {
                ViewBag.AdminLogs = await _context.ActivityLogs
                    .AsNoTracking()
                    .Include(al => al.User)
                    .Where(al => al.ProjectId == projectId)
                    .OrderByDescending(al => al.CreatedAt)
                    .ToListAsync();
            }

            return View(project);
        }

        // GET: Projects/Create
        public async Task<IActionResult> Create()
        {
            if (!await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_Create))
                return Forbid();

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            await PopulateProjectUserDropdownsAsync(userId);
            ViewBag.ForceTeamLead = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_ForceCreatorAsTeamLead);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Description,Status,Priority,StartDate,EndDate,OwnerId,TeamLeadId,LocationId")] Project project, int[] teamMemberIds, int[] followUpIds, int[] execIds)
        {
            if (!await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_Create))
                return Forbid();

            if (ModelState.IsValid)
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

                var teamMemberIdsArray = teamMemberIds ?? Array.Empty<int>();
                if (teamMemberIdsArray.Length > 0
                    && !await _userSelectionService.AreValidTeamMemberIdsAsync(User, teamMemberIdsArray))
                {
                    ModelState.AddModelError(string.Empty, "One or more selected project members are not valid.");
                    await PopulateProjectUserDropdownsAsync(project.OwnerId, project.TeamLeadId);
                    ViewBag.ForceTeamLead = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_ForceCreatorAsTeamLead);
                    return View(project);
                }

                var otherIds = (followUpIds ?? Array.Empty<int>()).Concat(execIds ?? Array.Empty<int>()).Distinct().ToArray();
                if (otherIds.Length > 0)
                {
                    var validIds = await _context.Users.Where(u => u.IsActive).Select(u => u.Id).ToListAsync();
                    if (!otherIds.All(id => validIds.Contains(id)))
                    {
                        ModelState.AddModelError(string.Empty, "One or more selected follow-up or executive members are not valid.");
                        await PopulateProjectUserDropdownsAsync(project.OwnerId, project.TeamLeadId);
                        ViewBag.ForceTeamLead = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_ForceCreatorAsTeamLead);
                        return View(project);
                    }
                }

                // Check for duplicate project name (case-insensitive)
                var nameExists = await _context.Projects
                    .AnyAsync(p => p.Name.ToLower() == project.Name.ToLower().Trim());
                if (nameExists)
                {
                    TempData["Error"] = $"A project named '{project.Name.Trim()}' already exists. Please choose a different name.";
                    return RedirectToAction(nameof(Index));
                }

                project.Name = project.Name.Trim();
                project.CreatorId = userId;
                project.CreatedAt = ServiceCore.Helpers.CairoTime.Now;
                project.UpdatedAt = null;

                bool forceTeamLead = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_ForceCreatorAsTeamLead);
                if (forceTeamLead)
                {
                    project.TeamLeadId = userId;
                }

                // Auto-set LocationId if not provided
                if (project.LocationId == null || project.LocationId == 0)
                {
                    var currentUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
                    project.LocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);
                }

                _context.Add(project);
                await _context.SaveChangesAsync(); // Save project first to generate ID

                // Add team members
                await SetProjectMembersAsync(project, teamMemberIds, followUpIds, execIds);
                
                await _context.SaveChangesAsync();
                
                // Send Email Notifications
                var owner = await _context.Users.FindAsync(project.OwnerId);
                var teamLead = await _context.Users.FindAsync(project.TeamLeadId);

                var projectUsers = new HashSet<User>();
                if (owner != null) projectUsers.Add(owner);
                if (teamLead != null) projectUsers.Add(teamLead);
                foreach (var tm in project.TeamMembers) projectUsers.Add(tm);
                foreach (var fm in project.FollowUpMembers) projectUsers.Add(fm);
                foreach (var em in project.ExecutiveMembers) projectUsers.Add(em);

                foreach (var u in projectUsers)
                {
                    if (!string.IsNullOrEmpty(u.Email))
                    {
                        await _emailService.SendEmailAsync(u.Email, $"New Project Created: {project.Name}", $"Hello {u.Name},<br><br>A new project '<strong>{project.Name}</strong>' has been created and you have been added to the team.<br><br>Please log in to view the details.");
                    }
                }

                // Log activity
                _context.ActivityLogs.Add(new ActivityLog
                {
                    Action = "Created Project",
                    Description = $"Project '{project.Name}' was created.",
                    ProjectId = project.Id,
                    UserId = userId,
                    LocationId = project.LocationId
                });
                HttpContext.Items["ActivityLogAdded"] = true;

                await _context.SaveChangesAsync(); // Save log
                return RedirectToAction(nameof(Index));
            }
            await PopulateProjectUserDropdownsAsync(project.OwnerId, project.TeamLeadId);
            ViewData["SelectedTeamMembers"] = teamMemberIds ?? Array.Empty<int>();
            ViewData["SelectedFollowUpMembers"] = followUpIds ?? Array.Empty<int>();
            ViewData["SelectedExecutiveMembers"] = execIds ?? Array.Empty<int>();
            ViewBag.ForceTeamLead = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_ForceCreatorAsTeamLead);
            return View(project);
        }

        // GET: Projects/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            int projectId = id.Value;

            var project = await _context.Projects
                .Include(p => p.TeamMembers)
                .Include(p => p.FollowUpMembers)
                .Include(p => p.ExecutiveMembers)
                .FirstOrDefaultAsync(p => p.Id == projectId);
            if (project == null) return NotFound();

            if (!await CanEditProjectAsync(project)) return Forbid();

            await PopulateProjectUserDropdownsAsync(project.OwnerId, project.TeamLeadId);
            ViewData["SelectedTeamMembers"] = project.TeamMembers.Select(tm => tm.Id).ToArray();
            ViewData["SelectedFollowUpMembers"] = project.FollowUpMembers.Select(tm => tm.Id).ToArray();
            ViewData["SelectedExecutiveMembers"] = project.ExecutiveMembers.Select(tm => tm.Id).ToArray();
            return View(project);
        }

        // POST: Projects/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,Status,Priority,StartDate,EndDate,OwnerId,TeamLeadId,LocationId")] Project project, int[] teamMemberIds, int[] followUpIds, int[] execIds)
        {
            if (id != project.Id) return NotFound();

            var existingProject = await _context.Projects
                .Include(p => p.TeamMembers)
                .Include(p => p.FollowUpMembers)
                .Include(p => p.ExecutiveMembers)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (existingProject == null) return NotFound();

            if (!await CanEditProjectAsync(existingProject)) return Forbid();

            var teamMemberIdsArray = teamMemberIds ?? Array.Empty<int>();
            if (teamMemberIdsArray.Length > 0
                && !await _userSelectionService.AreValidTeamMemberIdsAsync(User, teamMemberIdsArray))
            {
                ModelState.AddModelError(string.Empty, "One or more selected project members are not valid.");
            }

            var otherIds = (followUpIds ?? Array.Empty<int>()).Concat(execIds ?? Array.Empty<int>()).Distinct().ToArray();
            if (otherIds.Length > 0)
            {
                var validIds = await _context.Users.Where(u => u.IsActive).Select(u => u.Id).ToListAsync();
                if (!otherIds.All(id => validIds.Contains(id)))
                {
                    ModelState.AddModelError(string.Empty, "One or more selected follow-up or executive members are not valid.");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    bool canEditContent = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_EditContent) || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_Edit) || User.IsInRole("Admin");
                    bool canEditTeam = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_EditTeam) || User.IsInRole("Admin");

                    if (!canEditContent && !canEditTeam)
                    {
                        return Forbid();
                    }

                    if (canEditContent)
                    {
                        // Update scalar properties
                        existingProject.Name = project.Name;
                        existingProject.Description = project.Description;
                        existingProject.Status = project.Status;
                        existingProject.Priority = project.Priority;
                        existingProject.StartDate = project.StartDate;
                        existingProject.EndDate = project.EndDate;
                        if (project.LocationId.HasValue && project.LocationId.Value > 0)
                            existingProject.LocationId = project.LocationId;
                    }

                    if (canEditTeam)
                    {
                        existingProject.OwnerId = project.OwnerId;
                        existingProject.TeamLeadId = project.TeamLeadId;

                        // Update team members
                        existingProject.TeamMembers.Clear();
                        existingProject.FollowUpMembers.Clear();
                        existingProject.ExecutiveMembers.Clear();

                        await SetProjectMembersAsync(existingProject, teamMemberIds, followUpIds, execIds);
                    }

                    existingProject.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;

                    await _context.SaveChangesAsync();

                    // Log activity
                    var currentUserIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    int.TryParse(currentUserIdStr, out int currentUserIdInt);

                    _context.ActivityLogs.Add(new ActivityLog
                    {
                        Action = "Updated Project",
                        Description = $"Project '{existingProject.Name}' was updated.",
                        ProjectId = existingProject.Id,
                        UserId = currentUserIdInt != 0 ? currentUserIdInt : null,
                        LocationId = existingProject.LocationId
                    });
                    HttpContext.Items["ActivityLogAdded"] = true;
                    await _context.SaveChangesAsync(); // Save log
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProjectExists(project.Id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            await PopulateProjectUserDropdownsAsync(project.OwnerId, project.TeamLeadId);
            ViewData["SelectedTeamMembers"] = teamMemberIds ?? Array.Empty<int>();
            ViewData["SelectedFollowUpMembers"] = followUpIds ?? Array.Empty<int>();
            ViewData["SelectedExecutiveMembers"] = execIds ?? Array.Empty<int>();
            return View(project);
        }

        // POST: Projects/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var project = await _context.Projects
                .Include(p => p.TeamMembers)
                .Include(p => p.Tasks)
                    .ThenInclude(t => t.Assignees)
                .Include(p => p.Tasks)
                    .ThenInclude(t => t.Comments)
                .Include(p => p.Tasks)
                    .ThenInclude(t => t.Attachments)
                .Include(p => p.Milestones)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (project == null) return NotFound();

            if (!ProjectHasAccess(project)) return Forbid();

            using var transaction = await _context.Database.BeginTransactionAsync();

            // 1. Nullify ActivityLog ProjectId references
            var activityLogs = await _context.ActivityLogs
                .Where(al => al.ProjectId == project.Id)
                .ToListAsync();
            foreach (var log in activityLogs) log.ProjectId = null;
            await _context.SaveChangesAsync();

            // 2. Delete Comments and Attachments for all tasks
            var taskIds = project.Tasks.Select(t => t.Id).ToList();
            if (taskIds.Any())
            {
                var comments = await _context.Comments
                    .Where(c => taskIds.Contains(c.ProjectTaskId))
                    .ToListAsync();
                _context.Comments.RemoveRange(comments);

                var attachments = await _context.Attachments
                    .Where(a => taskIds.Contains(a.ProjectTaskId))
                    .ToListAsync();
                _context.Attachments.RemoveRange(attachments);
            }

            // 3. Clear many-to-many relationships for tasks (assignees)
            foreach (var task in project.Tasks)
            {
                task.Assignees.Clear();
            }

            // 4. Delete tasks and milestones
            _context.ProjectTasks.RemoveRange(project.Tasks);
            _context.Milestones.RemoveRange(project.Milestones);

            // 5. Clear project team members
            project.TeamMembers.Clear();

            // 6. Finally delete the project
            _context.Projects.Remove(project);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            // Log deletion activity
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int.TryParse(userIdStr, out int userId);
            _context.ActivityLogs.Add(new ActivityLog
            {
                Action = "Deleted Project",
                Description = $"Project '{project.Name}' was deleted.",
                UserId = userId != 0 ? userId : null,
                LocationId = project.LocationId
            });
            HttpContext.Items["ActivityLogAdded"] = true;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private async Task SetProjectMembersAsync(Project project, int[] teamMemberIds, int[] followUpIds, int[] execIds)
        {
            if (teamMemberIds != null && teamMemberIds.Length > 0)
            {
                var users = await _context.Users.Where(u => u.IsActive && teamMemberIds.Contains(u.Id)).ToListAsync();
                foreach (var u in users) project.TeamMembers.Add(u);
            }
            if (followUpIds != null && followUpIds.Length > 0)
            {
                var users = await _context.Users.Where(u => u.IsActive && followUpIds.Contains(u.Id)).ToListAsync();
                foreach (var u in users) project.FollowUpMembers.Add(u);
            }
            if (execIds != null && execIds.Length > 0)
            {
                var users = await _context.Users.Where(u => u.IsActive && execIds.Contains(u.Id)).ToListAsync();
                foreach (var u in users) project.ExecutiveMembers.Add(u);
            }
        }

        private async Task PopulateProjectUserDropdownsAsync(int? ownerId = null, int? teamLeadId = null)
        {
            var selectableUsers = await _userSelectionService.GetSelectableUsersAsync(User);
            var teamCandidates = await _userSelectionService.GetTeamMemberCandidatesAsync(User);
            
            var followUpExecUsers = selectableUsers
                .Where(u => u.Role != "Admin" && u.Role != "Team Leader")
                .OrderBy(u => u.Department)
                .ThenBy(u => u.Name)
                .ToList();

            ViewData["OwnerId"] = new SelectList(selectableUsers, "Id", "Name", ownerId);
            ViewData["TeamLeadId"] = new SelectList(selectableUsers, "Id", "Name", teamLeadId);
            ViewData["AllUsers"] = teamCandidates;
            ViewData["FollowUpUsers"] = followUpExecUsers;
            ViewData["ExecutiveUsers"] = followUpExecUsers;
            
            var locations = await _context.Locations.ToListAsync();
            ViewData["Locations"] = new SelectList(locations, "Id", "Name");
        }

        private bool ProjectHasAccess(Project project)
        {
            if (_permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_Manage).GetAwaiter().GetResult() || _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_View).GetAwaiter().GetResult() || User.IsInRole("Admin")) return true;

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

            return project.OwnerId == userId 
                || project.TeamLeadId == userId 
                || project.CreatorId == userId
                || project.TeamMembers.Any(tm => tm.Id == userId)
                || project.FollowUpMembers.Any(fm => fm.Id == userId)
                || project.ExecutiveMembers.Any(em => em.Id == userId);
        }

        private async Task<bool> CanEditProjectAsync(Project project)
        {
            if (!ProjectHasAccess(project)) return false;
            if (User.IsInRole("Admin")) return true;

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            var canEditAny = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_EditAny)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_Manage);
            if (canEditAny) return true;

            var canEditOwn = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_EditOwn)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Projects_Edit);
            if (!canEditOwn) return false;

            return project.CreatorId == userId
                || project.OwnerId == userId
                || project.TeamLeadId == userId
                || project.TeamMembers.Any(tm => tm.Id == userId)
                || project.FollowUpMembers.Any(fm => fm.Id == userId)
                || project.ExecutiveMembers.Any(em => em.Id == userId);
        }

        private bool ProjectExists(int id)
        {
            return _context.Projects.Any(e => e.Id == id);
        }
    }
}
