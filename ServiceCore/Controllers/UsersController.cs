using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;
using System;

namespace ServiceCore.Controllers
{
    [Authorize] // Simple authorization
    public class UsersController : Controller
    {
        private readonly ServiceCoreDbContext _context;
        private readonly ServiceCore.Services.IEmailService _emailService;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly ServiceCore.Services.IAccessScopeService _accessScopeService;

        public UsersController(ServiceCoreDbContext context, ServiceCore.Services.IEmailService emailService, IPasswordHasher<User> passwordHasher, ServiceCore.Services.IAccessScopeService accessScopeService)
        {
            _context = context;
            _emailService = emailService;
            _passwordHasher = passwordHasher;
            _accessScopeService = accessScopeService;
        }

        public async Task<IActionResult> Index()
        {
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;

            var currentUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var query = _context.Users.Include(u => u.Location).AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var scopeLocations = await _accessScopeService.GetAllowedLocationIdsAsync(User, "Users");
                query = scopeLocations.Count == 0 ? query.Where(_ => false) : query.Where(u => u.LocationId.HasValue && scopeLocations.Contains(u.LocationId.Value));
            }

            if (userLocationId.HasValue)
            {
                query = query.Where(u => u.LocationId == userLocationId.Value);
            }

            return View(await query.ToListAsync());
        }

        // GET: Users/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Users/Create (Simulated Invite)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Email,AdUsername,Role,Department,Position,PhoneNumber,LocationId,ReportsToId")] User user)
        {
            if (ModelState.IsValid)
            {
                // Auto-set LocationId if not provided
                if (user.LocationId == null || user.LocationId == 0)
                {
                    var currentUserIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    int.TryParse(currentUserIdString, out int currentUserId);
                    var currentUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUserId);
                    user.LocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);
                }

                // Create a user shell. Hash a temporary password so we never store plain text.
                user.IsActive = true;
                var tempPassword = GenerateTemporaryPassword();
                user.PasswordHash = _passwordHasher.HashPassword(user, tempPassword);

                _context.Add(user);
                await _context.SaveChangesAsync();

                // Log activity
                var logActorIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                int.TryParse(logActorIdStr, out int logActorId);

                _context.ActivityLogs.Add(new ActivityLog
                {
                    Action = "Created User",
                    Description = $"User '{user.Name}' ({user.Email}) was created with role {user.Role}.",
                    UserId = logActorId != 0 ? logActorId : null,
                    LocationId = user.LocationId
                });
                await _context.SaveChangesAsync();

                // In a real app we'd email the temp password or invite link.
                return RedirectToAction(nameof(Index));
            }
            return View(user);
        }

        public async Task<IActionResult> Invite()
        {
            await PopulateDropdowns();
            return View();
        }

        // POST: Users/Invite
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Invite(string email, string role, string department, int? locationId, string? adUsername)
        {
            if (string.IsNullOrEmpty(email))
            {
                ModelState.AddModelError("Email", "Email is required");
                await PopulateDropdowns(role, department);
                return View();
            }

            var existingUser = await _context.Users.AnyAsync(u => u.Email == email);
            if (existingUser)
            {
                ModelState.AddModelError("Email", "User with this email already exists");
                await PopulateDropdowns(role, department);
                return View();
            }

            var token = Guid.NewGuid().ToString();
            var newUser = new User
            {
                Name = "Pending User", // Placeholder until they complete registration
                Email = email,
                AdUsername = adUsername,
                Role = role,
                Department = department,
                LocationId = locationId,
                InviteToken = token,
                IsActive = false // Not active until registration complete
            };

            // Auto-set LocationId if not provided
            if (newUser.LocationId == null || newUser.LocationId == 0)
            {
                var curUidStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                int.TryParse(curUidStr, out int curUid);
                var curUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == curUid);
                newUser.LocationId = HttpContext.ResolveEffectiveLocationId(curUser?.LocationId);
            }

            // No password yet for invited users; they'll set it on completion.

            _context.Add(newUser);
            await _context.SaveChangesAsync();

            // Send notification email (Mock)
            var inviteLink = Url.Action("CompleteRegistration", "Account", new { token }, Request.Scheme);
            await _emailService.SendEmailAsync(
                email,
                "You're invited to ServiceCore!",
                $"Welcome! Click the link below to complete your registration:\n{inviteLink}");

            return RedirectToAction(nameof(Index));
        }

        // GET: Users/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            await PopulateDropdowns(user.Role, user.Department);
            return View(user);
        }

        // POST: Users/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Email,AdUsername,Role,Department,Position,PhoneNumber,IsActive,LocationId,ReportsToId")] User user)
        {
            if (id != user.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var existing = await _context.Users.FindAsync(user.Id);
                    if (existing == null) return NotFound();

                    existing.Name = user.Name;
                    existing.Email = user.Email;
                    existing.AdUsername = user.AdUsername;
                    existing.Role = user.Role;
                    existing.Department = user.Department;
                    existing.PhoneNumber = user.PhoneNumber;
                    existing.IsActive = user.IsActive;
                    existing.Position = user.Position;
                    existing.ReportsToId = user.ReportsToId == user.Id ? null : user.ReportsToId;
                    existing.LocationId = user.LocationId;

                    // Preserve existing.PasswordHash, existing.SecurityStamp, existing.InviteToken, etc.
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Users.Any(e => e.Id == user.Id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            // repopulate for the view when returning due to validation errors
            await PopulateDropdowns(user.Role, user.Department);
            return View(user);
        }

        private async Task PopulateDropdowns(string? selectedRole = null, string? selectedDept = null, int? selectedLocation = null)
        {
            ViewBag.Roles = await _context.Roles.Select(r => r.Name).ToListAsync();
            ViewBag.Departments = await _context.Departments.Select(d => d.Name).ToListAsync();
            ViewBag.Locations = await _context.Locations.OrderBy(l => l.Name).ToListAsync();
            ViewBag.Managers = await _context.Users.AsNoTracking().Where(u => u.IsActive && u.Name != "System Admin").OrderBy(u => u.Name).ToListAsync();
            ViewBag.SelectedRole = selectedRole;
            ViewBag.SelectedDepartment = selectedDept;
            ViewBag.SelectedLocation = selectedLocation;
        }

        // Helper method added to fix compile error
        private string GenerateTemporaryPassword()
        {
            // Simple robust temp password for now
            return Guid.NewGuid().ToString("N").Substring(0, 8) + "Temp!1";
        }
    }
}
