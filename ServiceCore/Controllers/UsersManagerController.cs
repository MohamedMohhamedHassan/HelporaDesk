using System.Linq;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;
using ServiceCore.Services;

namespace ServiceCore.Controllers
{
    public class UsersManagerController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly IPasswordHasher<User> _passwordHasher;

        public UsersManagerController(ServiceCoreDbContext db, IPasswordHasher<User> passwordHasher)
        {
            _db = db;
            _passwordHasher = passwordHasher;
        }

        private sealed class ScopeSelection
        {
            public int[]? LocationIds { get; set; }
            public string[]? Departments { get; set; }
        }

        public IActionResult Index(string? role)
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var currentRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;

            var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var query = _db.Users.AsQueryable();

            // Apply Location Filter
            if (userLocationId.HasValue)
            {
                query = query.Where(u => u.LocationId == userLocationId.Value);
            }

            var roles = _db.Users.AsNoTracking()
                .Where(u => !string.IsNullOrWhiteSpace(u.Role))
                .Select(u => u.Role!)
                .Distinct()
                .OrderBy(r => r)
                .ToList();
            ViewBag.Roles = roles;
            ViewBag.SelectedRole = role;
            if (!string.IsNullOrWhiteSpace(role))
            {
                query = query.Where(u => u.Role == role);
            }

            var users = query.OrderBy(u => u.Name).ToList();
            return View(users);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.Roles = _db.Roles.Select(r => r.Name).ToList();
            ViewBag.Departments = _db.Departments.Select(d => d.Name).ToList();
            ViewBag.Managers = _db.Users.Where(u => u.Role == "Admin" || u.Role == "Agent" || u.Role == "Technical").OrderBy(u => u.Name).ToList();
            ViewBag.Locations = _db.Locations.OrderBy(l => l.Name).ToList();
            return View();
        }

        [HttpPost]
        public IActionResult Create(User user, string initialPassword)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Roles = _db.Roles.Select(r => r.Name).ToList();
                ViewBag.Departments = _db.Departments.Select(d => d.Name).ToList();
                ViewBag.Managers = _db.Users.Where(u => u.Role == "Admin" || u.Role == "Agent" || u.Role == "Technical").OrderBy(u => u.Name).ToList();
                ViewBag.Locations = _db.Locations.OrderBy(l => l.Name).ToList();
                return View(user);
            }

            if (!string.IsNullOrWhiteSpace(initialPassword))
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, initialPassword);
            }

            // Auto-set LocationId if not provided
            if (user.LocationId == null)
            {
                var currentUserIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                int.TryParse(currentUserIdString, out int currentUserId);
                var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == currentUserId);
                user.LocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);
            }

            try
            {
                _db.Users.Add(user);
                user.AutoAssignEnabled = true; // Default for new users
                _db.SaveChanges();

                // Log activity
                var logActorIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                int.TryParse(logActorIdStr, out int logActorId);

                _db.ActivityLogs.Add(new ActivityLog
                {
                    Action = "Created User (via Manager)",
                    Description = $"New user '{user.Name}' ({user.Email}) was created manually by an administrator.",
                    UserId = logActorId != 0 ? logActorId : null,
                    LocationId = user.LocationId
                });
                _db.SaveChanges();
                TempData["Success"] = $"User '{user.Name}' created successfully.";
            }
            catch (Exception ex)
            {
                var error = ex.InnerException?.Message ?? ex.Message;
                TempData["Error"] = $"Failed to create user: {error}";
                ViewBag.Roles = _db.Roles.Select(r => r.Name).ToList();
                ViewBag.Departments = _db.Departments.Select(d => d.Name).ToList();
                ViewBag.Managers = _db.Users.Where(u => u.Role == "Admin" || u.Role == "Agent" || u.Role == "Technical").OrderBy(u => u.Name).ToList();
                ViewBag.Locations = _db.Locations.OrderBy(l => l.Name).ToList();
                return View(user);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var user = _db.Users.FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();

            ViewBag.Roles = _db.Roles.Select(r => r.Name).ToList();
            ViewBag.Departments = _db.Departments.Select(d => d.Name).ToList();
            ViewBag.Managers = _db.Users.Where(u => u.Role == "Admin" || u.Role == "Agent" || u.Role == "Technical").OrderBy(u => u.Name).ToList();
            ViewBag.Locations = _db.Locations.OrderBy(l => l.Name).ToList();

            return View(user);
        }

        [HttpPost]
        public IActionResult Edit(User user)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Roles = _db.Roles.Select(r => r.Name).ToList();
                ViewBag.Departments = _db.Departments.Select(d => d.Name).ToList();
                ViewBag.Managers = _db.Users.Where(u => u.Role == "Admin" || u.Role == "Agent" || u.Role == "Technical").OrderBy(u => u.Name).ToList();
                ViewBag.Locations = _db.Locations.OrderBy(l => l.Name).ToList();
                return View(user);
            }

            try
            {
                // Replace direct Update to avoid overwriting sensitive fields (password, tokens, etc.)
                var existing = _db.Users.Find(user.Id);
                if (existing == null) return NotFound();
                existing.Name = user.Name;
                existing.Email = user.Email;
                existing.Role = user.Role;
                existing.Department = user.Department;
                existing.Position = user.Position;
                existing.PhoneNumber = user.PhoneNumber;
                existing.IsActive = user.IsActive;
                existing.AutoAssignEnabled = user.AutoAssignEnabled;
                existing.ApprovalManagerId = user.ApprovalManagerId;
                existing.LocationId = user.LocationId;
                _db.SaveChanges();

                // Log activity
                var userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                int.TryParse(userIdStr, out int uIdInt);

                _db.ActivityLogs.Add(new ActivityLog
                {
                    Action = "Updated User (via Manager)",
                    Description = $"User details for '{existing.Name}' ({existing.Email}) were modified.",
                    UserId = uIdInt != 0 ? uIdInt : null,
                    LocationId = existing.LocationId
                });
                _db.SaveChanges();
                TempData["Success"] = $"User '{existing.Name}' updated successfully.";
            }
            catch (Exception ex)
            {
                var error = ex.InnerException?.Message ?? ex.Message;
                TempData["Error"] = $"Failed to update user: {error}";
                ViewBag.Roles = _db.Roles.Select(r => r.Name).ToList();
                ViewBag.Departments = _db.Departments.Select(d => d.Name).ToList();
                ViewBag.Managers = _db.Users.Where(u => u.Role == "Admin" || u.Role == "Agent" || u.Role == "Technical").OrderBy(u => u.Name).ToList();
                ViewBag.Locations = _db.Locations.OrderBy(l => l.Name).ToList();
                return View(user);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult ChangePassword(int id)
        {
            var user = _db.Users.FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();
            return View(user);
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

            user.PasswordHash = _passwordHasher.HashPassword(user, newPassword);
            _db.Users.Update(user);
            _db.SaveChanges();

            TempData["Success"] = $"Password for {user.Name} updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            int userId = id.Value;

            var user = await _db.Users
                .Include(u => u.SubmittedTickets)
                .Include(u => u.AssignedTickets)
                .Include(u => u.Assets)
                .Include(u => u.AssignedTasks)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null) return NotFound();

            return View(user);
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            var user = _db.Users
                .Include(u => u.SubmittedTickets)
                .Include(u => u.AssignedTickets)
                .Include(u => u.AssignedTasks)
                .Include(u => u.JoinedProjects)
                .FirstOrDefault(u => u.Id == id);

            if (user == null) return NotFound();

            var userName = user.Name;
            var userEmail = user.Email;

            // EXPLICIT CHECK FOR LINKS
            var links = new List<string>();
            if (user.SubmittedTickets.Any()) links.Add($"{user.SubmittedTickets.Count} Submitted Tickets");
            if (user.AssignedTickets.Any()) links.Add($"{user.AssignedTickets.Count} Assigned Tickets");
            if (user.AssignedTasks.Any()) links.Add($"{user.AssignedTasks.Count} Assigned Tasks");
            if (user.JoinedProjects.Any()) links.Add($"{user.JoinedProjects.Count} Joined Projects");

            if (links.Any())
            {
                // Soft Delete Fallback with Message
                user.IsActive = false;
                _db.Users.Update(user);
                _db.SaveChanges();

                TempData["Info"] = $"Cannot delete '{userName}' because this user is linked to: {string.Join(", ", links)}. The user has been DEACTIVATED instead to preserve your system history.";
            }
            else
            {
                try
                {
                    // Clear all FK references that would block deletion
                    var activityLogs = _db.ActivityLogs.Where(a => a.UserId == id).ToList();
                    foreach (var log in activityLogs) log.UserId = null;

                    // Notifications have non-nullable UserId, so remove them
                    var notifications = _db.Notifications.Where(n => n.UserId == id).ToList();
                    _db.Notifications.RemoveRange(notifications);

                    var comments = _db.TicketComments.Where(c => c.UserId == id).ToList();
                    foreach (var c in comments) c.UserId = null;

                    // Monitoring Agents - unlink or delete logs
                    var agents = _db.MonitoringAgents.Where(a => a.HelporaUserId == id).ToList();
                    foreach (var agent in agents) 
                    {
                        agent.HelporaUserId = null;
                        // Optionally delete logs if they are too tied to this user
                        // var logs = _db.MonitoringLogs.Where(l => l.AgentId == agent.Id).ToList();
                        // _db.MonitoringLogs.RemoveRange(logs);
                    }

                    _db.SaveChanges();

                    _db.Users.Remove(user);
                    _db.SaveChanges();
                    TempData["Success"] = $"User '{userName}' has been completely deleted. Their activity logs, comments, and monitoring links have been cleared.";
                }
                catch (Exception ex)
                {
                    // If still fails, fallback to soft delete
                    _db.ChangeTracker.Clear();
                    var fallbackUser = _db.Users.Find(id);
                    if (fallbackUser != null)
                    {
                        fallbackUser.IsActive = false;
                        _db.SaveChanges();
                    }
                    var error = ex.InnerException?.Message ?? ex.Message;
                    TempData["Info"] = $"Could not fully delete '{userName}' ({error}). The user has been DEACTIVATED instead.";
                }
            }

            // Log activity (best effort, don't crash if this fails)
            try
            {
                var currentUserIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                int.TryParse(currentUserIdString, out int currentUserId);

                _db.ActivityLogs.Add(new ActivityLog
                {
                    Action = "User Removed/Deactivated",
                    Description = $"Administrator attempted to delete '{userName}' ({userEmail}). Result: {(links.Any() ? "Deactivated (Linked Data)" : "Deleted")}",
                    UserId = currentUserId != 0 ? currentUserId : null,
                    LocationId = user.LocationId ?? 0 // Use 0 as fallback to avoid null/missing column issues if schema hasn't updated yet
                });
                _db.SaveChanges();
            }
            catch { /* non-critical log failure, continue */ }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Export()
        {
            var users = _db.Users.OrderBy(u => u.Id).ToList();
            var sb = new StringBuilder();
            sb.AppendLine("Id,Name,Role,Department");
            foreach (var u in users)
            {
                var name = (u.Name ?? string.Empty).Replace("\"", "\"\"");
                var role = (u.Role ?? string.Empty).Replace("\"", "\"\"");
                var dept = (u.Department ?? string.Empty).Replace("\"", "\"\"");
                sb.AppendLine($"{u.Id},\"{name}\",\"{role}\",\"{dept}\"");
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/csv", "users.csv");
        }
    }
}
