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
using Microsoft.AspNetCore.Authorization;

namespace ServiceCore.Controllers
{
    [Authorize]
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
        [ValidateAntiForgeryToken]
        public IActionResult Create(UserCreateInputModel input)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Roles = _db.Roles.Select(r => r.Name).ToList();
                ViewBag.Departments = _db.Departments.Select(d => d.Name).ToList();
                ViewBag.Managers = _db.Users.Where(u => u.Role == "Admin" || u.Role == "Agent" || u.Role == "Technical").OrderBy(u => u.Name).ToList();
                ViewBag.Locations = _db.Locations.OrderBy(l => l.Name).ToList();
                return View(input);
            }

            if (!User.IsInRole("Admin") && !string.IsNullOrWhiteSpace(input.Role) && !string.Equals(input.Role, "User", StringComparison.OrdinalIgnoreCase))
                return Forbid();

            var role = string.IsNullOrWhiteSpace(input.Role) ? "User" : input.Role.Trim();
            if (!_db.Roles.Any(r => r.Name == role))
                return BadRequest("Unknown role.");

            var user = new User
            {
                Name = input.Name.Trim(),
                Email = input.Email.Trim(),
                AdUsername = input.AdUsername,
                Role = role,
                Department = input.Department,
                Position = input.Position,
                PhoneNumber = input.PhoneNumber,
                LocationId = input.LocationId,
                ReportsToId = input.ReportsToId,
                ApprovalManagerId = input.ApprovalManagerId,
                IsActive = true,
                AutoAssignEnabled = true
            };

            if (!string.IsNullOrWhiteSpace(input.InitialPassword))
                user.PasswordHash = _passwordHasher.HashPassword(user, input.InitialPassword);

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
                return View(input);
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

            return View(new UserEditInputModel
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                AdUsername = user.AdUsername,
                Role = user.Role,
                Department = user.Department,
                Position = user.Position,
                PhoneNumber = user.PhoneNumber,
                LocationId = user.LocationId,
                ReportsToId = user.ReportsToId,
                ApprovalManagerId = user.ApprovalManagerId
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(UserEditInputModel input)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Roles = _db.Roles.Select(r => r.Name).ToList();
                ViewBag.Departments = _db.Departments.Select(d => d.Name).ToList();
                ViewBag.Managers = _db.Users.Where(u => u.Role == "Admin" || u.Role == "Agent" || u.Role == "Technical").OrderBy(u => u.Name).ToList();
                ViewBag.Locations = _db.Locations.OrderBy(l => l.Name).ToList();
                return View(input);
            }

            try
            {
                // Replace direct Update to avoid overwriting sensitive fields (password, tokens, etc.)
                var existing = _db.Users.Find(input.Id);
                if (existing == null) return NotFound();
                if (!User.IsInRole("Admin") && !string.Equals(existing.Role, input.Role, StringComparison.OrdinalIgnoreCase))
                    return Forbid();

                existing.Name = input.Name.Trim();
                existing.Email = input.Email.Trim();
                existing.AdUsername = input.AdUsername;
                existing.Role = User.IsInRole("Admin") ? input.Role : existing.Role;
                existing.Department = input.Department;
                existing.Position = input.Position;
                existing.PhoneNumber = input.PhoneNumber;
                existing.ApprovalManagerId = input.ApprovalManagerId;
                existing.ReportsToId = input.ReportsToId == existing.Id ? null : input.ReportsToId;
                existing.LocationId = input.LocationId;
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
                return View(input);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult ChangePassword(int id)
        {
            var user = _db.Users.FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePassword(UserPasswordResetInputModel input)
        {
            var user = _db.Users.FirstOrDefault(u => u.Id == input.Id);
            if (user == null) return NotFound();

            if (!ModelState.IsValid)
            {
                return View(user);
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, input.NewPassword);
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
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            if (!User.IsInRole("Admin")) return Forbid();

            var user = _db.Users.FirstOrDefault(u => u.Id == id);

            if (user == null) return NotFound();

            user.IsActive = false;
            _db.SaveChanges();
            TempData["Info"] = $"User '{user.Name}' was deactivated. User records and history are retained.";

            // Log activity (best effort, don't crash if this fails)
            try
            {
                var currentUserIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                int.TryParse(currentUserIdString, out int currentUserId);

                _db.ActivityLogs.Add(new ActivityLog
                {
                    Action = "User Removed/Deactivated",
                    Description = $"Administrator deactivated user '{user.Name}'. Existing records were retained.",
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
