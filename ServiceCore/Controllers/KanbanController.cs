using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;
using System.Security.Claims;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class KanbanController : Controller
    {
        private readonly ServiceCoreDbContext _context;
        private readonly ServiceCore.Services.IPermissionService _permissionService;

        public KanbanController(ServiceCoreDbContext context, ServiceCore.Services.IPermissionService permissionService)
        {
            _context = context;
            _permissionService = permissionService;
        }

        public async Task<IActionResult> Index(int? projectId)
        {
            var tasksQuery = _context.ProjectTasks
                .Include(t => t.Project).ThenInclude(p => p.TeamMembers)
                .Include(t => t.Assignee)
                // Removed Include(t => t.Assignees) to avoid translation issues
                .AsQueryable();

            // Role-based visibility
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

            var currentUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            if (projectId.HasValue)
            {
                int pId = projectId.Value;
                tasksQuery = tasksQuery.Where(t => t.ProjectId == pId);
                ViewData["ProjectId"] = pId;
            }

            bool isSuperAdmin = string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase);
            bool viewOnlyAssigned = !isSuperAdmin && await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Tasks_ViewOnlyAssigned);

            if (viewOnlyAssigned)
            {
                tasksQuery = tasksQuery.Where(t => t.AssigneeId == userId || t.Assignees.Any(a => a.Id == userId));
            }
            else
            {
                bool canViewAll = isSuperAdmin ||
                                  string.Equals(role, "Agent", StringComparison.OrdinalIgnoreCase) || 
                                  string.Equals(role, "Technical", StringComparison.OrdinalIgnoreCase);

                if (!canViewAll)
                {
                    // Non-admins see tasks assigned to them OR tasks in projects where they are owner/teamlead/member
                    tasksQuery = tasksQuery.Where(t => t.AssigneeId == userId ||
                        (t.Project != null && (t.Project.OwnerId == userId || t.Project.TeamLeadId == userId || t.Project.TeamMembers.Any(tm => tm.Id == userId))));
                }

                // Apply Location Filter (Super Admin sees all locations)
                if (!isSuperAdmin && userLocationId.HasValue && canViewAll)
                {
                    tasksQuery = tasksQuery.Where(t => t.Project.LocationId == userLocationId.Value);
                }
            }

            var tasks = await tasksQuery.ToListAsync();
            return View(tasks);
        }

        [HttpPost]
        public async Task<IActionResult> MoveTask(int taskId, string newStatus)
        {
            var task = await _context.ProjectTasks.FindAsync(taskId);
            if (task == null) return NotFound();

            task.Status = newStatus;
            _context.Update(task);
            await _context.SaveChangesAsync();

            return Ok();
        }
    }
}
