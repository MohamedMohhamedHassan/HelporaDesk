using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Models;

namespace ServiceCore.Controllers
{
    public class HomeController : Controller
    {
        private readonly ServiceCore.Data.ServiceCoreDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly ServiceCore.Services.IPermissionService _permissionService;

        public HomeController(ServiceCore.Data.ServiceCoreDbContext db, IWebHostEnvironment env, ServiceCore.Services.IPermissionService permissionService)
        {
            _db = db;
            _env = env;
            _permissionService = permissionService;
        }

        public async Task<IActionResult> Index(string? period, DateTime? startDate, DateTime? endDate)
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int uid) ? uid : 0;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;

            var canViewAdmin = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Dashboard_Admin_View);
            var canViewTeamLeader = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Dashboard_TeamLeader_View);
            var canViewUser = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Dashboard_User_View);

            var isAdmin = canViewAdmin || role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                          role.Equals("Administrator", StringComparison.OrdinalIgnoreCase) ||
                          role.Equals("Manager", StringComparison.OrdinalIgnoreCase);
            var isTeamLeader = (!isAdmin && canViewTeamLeader) || role.Equals("Technical", StringComparison.OrdinalIgnoreCase) ||
                              role.Equals("Team Leader", StringComparison.OrdinalIgnoreCase) ||
                              role.Equals("Operation", StringComparison.OrdinalIgnoreCase);

            if (isTeamLeader && !isAdmin)
                return RedirectToAction(nameof(TeamLeaderDashboard));
            if (!isAdmin && !isTeamLeader && canViewUser)
                return RedirectToAction(nameof(UserDashboard));
            if (!isAdmin && !isTeamLeader && !canViewUser)
                return RedirectToAction(nameof(UserDashboard)); // fallback

            // Location handling
            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            int? locationId = HttpContext.ResolveEffectiveLocationId(user?.LocationId);

            // Dashboard reporting period. Date ranges are inclusive for the user and exclusive in SQL.
            var today = CairoTime.Now.Date;
            var selectedPeriod = period?.Trim().ToLowerInvariant() ?? "30";
            DateTime? rangeStart = null;
            DateTime? rangeEndExclusive = null;
            string periodLabel;
            string? rangeError = null;

            if (selectedPeriod == "all")
            {
                periodLabel = "All time";
            }
            else if (selectedPeriod == "custom" && startDate.HasValue && endDate.HasValue && startDate.Value.Date <= endDate.Value.Date && endDate.Value.Date <= today)
            {
                rangeStart = startDate.Value.Date;
                rangeEndExclusive = endDate.Value.Date.AddDays(1);
                periodLabel = $"{rangeStart.Value:MMM d, yyyy} – {endDate.Value.Date:MMM d, yyyy}";
            }
            else
            {
                if (selectedPeriod == "custom")
                    rangeError = endDate.HasValue && endDate.Value.Date > today
                        ? "The end date cannot be in the future."
                        : "Choose a valid start date and end date.";

                var days = selectedPeriod switch
                {
                    "7" => 7,
                    "60" => 60,
                    "90" => 90,
                    "365" => 365,
                    _ => 30
                };
                selectedPeriod = days.ToString(CultureInfo.InvariantCulture);
                rangeStart = today.AddDays(-(days - 1));
                rangeEndExclusive = today.AddDays(1);
                periodLabel = $"Last {days} days";
            }

            ViewBag.DashboardPeriod = selectedPeriod;
            ViewBag.DashboardPeriodLabel = periodLabel;
            ViewBag.DashboardMaxDate = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            ViewBag.DashboardStartDate = selectedPeriod == "custom"
                ? startDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : rangeStart?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            ViewBag.DashboardEndDate = selectedPeriod == "custom"
                ? endDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : rangeEndExclusive.HasValue
                    ? rangeEndExclusive.Value.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : null;
            ViewBag.DashboardRangeError = rangeError;

            // Set defaults so one failed widget doesn't crash the page
            ViewBag.TotalTickets = 0;
            ViewBag.OpenTickets = 0;
            ViewBag.SlaCompliance = 100.0;
            ViewBag.LongTimeTickets = new List<Ticket>();
            ViewBag.TicketActivity = new List<TicketActivityPoint>();
            ViewBag.TotalProjects = 0;
            ViewBag.ActiveProjects = 0;
            ViewBag.TotalTasks = 0;
            ViewBag.OverdueTasks = 0;
            ViewBag.ActiveProblems = 0;
            ViewBag.KnownErrors = 0;
            ViewBag.ActiveChanges = 0;
            ViewBag.EmergencyChanges = 0;
            ViewBag.TotalAssets = 0;
            ViewBag.ActiveContracts = 0;
            ViewBag.PublishedSolutions = 0;

            // Ticket metrics — isolated
            try
            {
                var tickets = _db.Tickets.AsQueryable();
                if (locationId.HasValue)
                    tickets = tickets.Where(t => t.LocationId == locationId.Value);
                if (rangeStart.HasValue && rangeEndExclusive.HasValue)
                    tickets = tickets.Where(t => t.CreatedAt >= rangeStart.Value && t.CreatedAt < rangeEndExclusive.Value);

                ViewBag.TotalTickets = await tickets.CountAsync();
                ViewBag.OpenTickets = await tickets.CountAsync(t => t.Status != null && t.Status.Name != "Closed" && t.Status.Name != "Resolved");
                var totalSla = await tickets.CountAsync(t => t.DueDate != null);
                var compliantClosed = await tickets.CountAsync(t => t.Status != null && (t.Status.Name == "Closed" || t.Status.Name == "Resolved") && t.ResolutionDate <= t.DueDate);
                var compliantOpen = await tickets.CountAsync(t => t.Status != null && (t.Status.Name != "Closed" && t.Status.Name != "Resolved") && ServiceCore.Helpers.CairoTime.Now <= t.DueDate);
                ViewBag.SlaCompliance = totalSla > 0 ? (double)(compliantClosed + compliantOpen) / totalSla * 100 : 100;

                var staleThreshold = ServiceCore.Helpers.CairoTime.Now.AddDays(-7);
                ViewBag.LongTimeTickets = await tickets
                    .Include(t => t.Status)
                    .Include(t => t.Priority)
                    .Include(t => t.Category)
                    .Where(t => t.Status != null && (t.Status.Name != "Closed" && t.Status.Name != "Resolved") && t.CreatedAt <= staleThreshold)
                    .OrderBy(t => t.CreatedAt)
                    .Take(5)
                    .ToListAsync();

                var earliestTicketDate = rangeStart;
                if (!earliestTicketDate.HasValue)
                    earliestTicketDate = await tickets.Select(t => (DateTime?)t.CreatedAt).MinAsync();
                var chartStart = (earliestTicketDate ?? today.AddDays(-29)).Date;
                var chartEnd = (rangeEndExclusive ?? today.AddDays(1)).Date;
                var chartSpanDays = Math.Max(1, (chartEnd - chartStart).Days);
                var dailyTicketActivity = await tickets
                    .GroupBy(t => t.CreatedAt.Date)
                    .Select(group => new { Date = group.Key, Count = group.Count() })
                    .ToListAsync();
                var bucketCounts = new int[5];
                foreach (var day in dailyTicketActivity)
                {
                    var dayOffset = Math.Max(0, (day.Date.Date - chartStart).Days);
                    var bucketIndex = Math.Min(4, dayOffset * 5 / chartSpanDays);
                    bucketCounts[bucketIndex] += day.Count;
                }
                var maxBucketCount = bucketCounts.Max();
                ViewBag.TicketActivity = Enumerable.Range(0, 5)
                    .Select(index => new TicketActivityPoint
                    {
                        Label = chartStart.AddDays((int)Math.Floor(chartSpanDays * index / 5d)).ToString("MMM d", CultureInfo.InvariantCulture),
                        Count = bucketCounts[index],
                        HeightPercent = maxBucketCount == 0 ? 0 : Math.Max(8, bucketCounts[index] * 100 / maxBucketCount)
                    })
                    .ToList();
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"Dashboard ticket metrics error: {ex.Message}");
            }

            // Project/Task metrics — isolated
            try
            {
                var projects = _db.Projects.AsQueryable();
                if (locationId.HasValue)
                    projects = projects.Where(p => p.LocationId == locationId.Value);
                if (rangeStart.HasValue && rangeEndExclusive.HasValue)
                    projects = projects.Where(p => p.CreatedAt >= rangeStart.Value && p.CreatedAt < rangeEndExclusive.Value);
                ViewBag.TotalProjects = await projects.CountAsync();
                ViewBag.ActiveProjects = await projects.CountAsync(p => p.Status == "In Progress" || p.Status == "Active");

                var tasks = _db.ProjectTasks.AsQueryable();
                if (locationId.HasValue)
                    tasks = tasks.Where(t => t.Project.LocationId == locationId.Value);
                if (rangeStart.HasValue && rangeEndExclusive.HasValue)
                    tasks = tasks.Where(t => t.CreatedAt >= rangeStart.Value && t.CreatedAt < rangeEndExclusive.Value);
                ViewBag.TotalTasks = await tasks.CountAsync();
                ViewBag.OverdueTasks = await tasks.CountAsync(t => t.Status != "Completed" && t.DueDate < ServiceCore.Helpers.CairoTime.Now);
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"Dashboard project/task metrics error: {ex.Message}");
            }

            // Problem metrics — isolated
            try
            {
                var problems = _db.Problems.AsQueryable();
                if (locationId.HasValue)
                    problems = problems.Where(p => p.LocationId == locationId.Value);
                ViewBag.ActiveProblems = await problems.CountAsync(p => p.Status != "Closed" && p.Status != "Resolved");
                ViewBag.KnownErrors = await problems.CountAsync(p => p.Status == "Known Error");
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"Dashboard problem metrics error: {ex.Message}");
            }

            // Change metrics — isolated
            try
            {
                var changes = _db.ChangeRequests.AsQueryable();
                if (locationId.HasValue)
                    changes = changes.Where(c => c.LocationId == locationId.Value);
                ViewBag.ActiveChanges = await changes.CountAsync(c => c.Status != "Closed" && c.Status != "Rejected");
                ViewBag.EmergencyChanges = await changes.CountAsync(c => c.Type == "Emergency" && c.Status != "Closed" && c.Status != "Rejected");
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"Dashboard change metrics error: {ex.Message}");
            }

            // Asset/Contract/Solution metrics — isolated
            try
            {
                var assets = _db.Assets.AsQueryable();
                if (locationId.HasValue)
                    assets = assets.Where(a => a.LocationId == locationId.Value);
                ViewBag.TotalAssets = await assets.CountAsync();

                var contracts = _db.Contracts.AsQueryable();
                if (locationId.HasValue)
                    contracts = contracts.Where(c => c.LocationId == locationId.Value);
                ViewBag.ActiveContracts = await contracts.CountAsync(c => c.Status == "Active");

                var solutions = _db.Solutions.AsQueryable();
                if (locationId.HasValue)
                    solutions = solutions.Where(s => s.LocationId == locationId.Value);
                ViewBag.PublishedSolutions = await solutions.CountAsync(s => s.Status == "Published");
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"Dashboard asset/contract/solution metrics error: {ex.Message}");
            }

            return View();
        }

        /// <summary>
        /// Development-only visual preview for the ARB dashboard system.
        /// It intentionally uses sample values and never reads from the database.
        /// </summary>
        [AllowAnonymous]
        public IActionResult Preview()
        {
            if (!_env.IsDevelopment())
                return NotFound();

            return View();
        }

        // Team Leader dashboard filtered by the current user's department.
        [Authorize]
        public async Task<IActionResult> TeamLeaderDashboard()
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int uid) ? uid : 0;

            var currentUser = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            var department = currentUser?.Department?.Trim();

            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;
            
            List<int> departmentUserIds = new List<int>();

            if (role.Equals("Operation", StringComparison.OrdinalIgnoreCase))
            {
                departmentUserIds = await _db.Users
                    .AsNoTracking()
                    .Where(u => u.Department != null && (u.Department.Trim() == "Call Center" || u.Department.Trim() == "Sales"))
                    .Select(u => u.Id)
                    .ToListAsync();
            }
            else
            {
                departmentUserIds = string.IsNullOrWhiteSpace(department)
                    ? new List<int> { userId }
                    : await _db.Users
                        .AsNoTracking()
                        .Where(u => u.Department != null && u.Department.Trim() == department)
                        .Select(u => u.Id)
                        .ToListAsync();
            }

            if (!departmentUserIds.Contains(userId))
            {
                departmentUserIds.Add(userId);
            }

            var directlyRelatedProjectIds = await _db.Projects
                .Where(p =>
                    (p.OwnerId.HasValue && departmentUserIds.Contains(p.OwnerId.Value)) ||
                    (p.TeamLeadId.HasValue && departmentUserIds.Contains(p.TeamLeadId.Value)) ||
                    p.TeamMembers.Any(tm => departmentUserIds.Contains(tm.Id)))
                .Select(p => p.Id)
                .ToListAsync();

            var taskRelatedProjectIds = await _db.ProjectTasks
                .Where(t =>
                    (t.AssigneeId.HasValue && departmentUserIds.Contains(t.AssigneeId.Value)) ||
                    (t.CreatedById.HasValue && departmentUserIds.Contains(t.CreatedById.Value)) ||
                    t.Assignees.Any(a => departmentUserIds.Contains(a.Id)))
                .Select(t => t.ProjectId)
                .Distinct()
                .ToListAsync();

            var projectIds = directlyRelatedProjectIds
                .Union(taskRelatedProjectIds)
                .Distinct()
                .ToList();

            var myProjects = await _db.Projects
                .Include(p => p.TeamMembers)
                .Where(p => projectIds.Contains(p.Id))
                .ToListAsync();

            var taskQuery = _db.ProjectTasks.Where(t => projectIds.Contains(t.ProjectId));
            var totalTasks = await taskQuery.CountAsync();
            var overdueTasks = await taskQuery.CountAsync(t => t.Status != "Done" && t.Status != "Completed" && t.DueDate < ServiceCore.Helpers.CairoTime.Now);

            var staleThreshold = ServiceCore.Helpers.CairoTime.Now.AddDays(-7);
            var longTasks = await _db.ProjectTasks
                .Include(t => t.Project)
                .Where(t => projectIds.Contains(t.ProjectId) && t.Status != "Done" && t.Status != "Completed" && t.CreatedAt <= staleThreshold)
                .OrderBy(t => t.CreatedAt)
                .Take(10)
                .ToListAsync();

            var longProjects = myProjects.Where(p => p.Status != "Completed" && p.EndDate < ServiceCore.Helpers.CairoTime.Now).ToList();

            ViewBag.TotalProjects = myProjects.Count;
            ViewBag.ActiveProjects = myProjects.Count(p => p.Status == "Active" || p.Status == "In Progress");
            ViewBag.TotalTasks = totalTasks;
            ViewBag.OverdueTasks = overdueTasks;
            ViewBag.LongTimeTasks = longTasks;
            ViewBag.LongTimeProjects = longProjects;
            ViewBag.DepartmentName = string.IsNullOrWhiteSpace(department) ? "My Department" : department;
            ViewBag.DepartmentUsersCount = departmentUserIds.Count;

            return View();
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetTeamLeaderLiveMetrics()
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int uid) ? uid : 0;

            var currentUser = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            var department = currentUser?.Department?.Trim();

            var departmentUserIds = string.IsNullOrWhiteSpace(department)
                ? new List<int> { userId }
                : await _db.Users
                    .AsNoTracking()
                    .Where(u => u.Department != null && u.Department.Trim() == department)
                    .Select(u => u.Id)
                    .ToListAsync();

            if (!departmentUserIds.Contains(userId))
            {
                departmentUserIds.Add(userId);
            }

            var directlyRelatedProjectIds = await _db.Projects
                .Where(p =>
                    (p.OwnerId.HasValue && departmentUserIds.Contains(p.OwnerId.Value)) ||
                    (p.TeamLeadId.HasValue && departmentUserIds.Contains(p.TeamLeadId.Value)) ||
                    p.TeamMembers.Any(tm => departmentUserIds.Contains(tm.Id)))
                .Select(p => p.Id)
                .ToListAsync();

            var taskRelatedProjectIds = await _db.ProjectTasks
                .Where(t =>
                    (t.AssigneeId.HasValue && departmentUserIds.Contains(t.AssigneeId.Value)) ||
                    (t.CreatedById.HasValue && departmentUserIds.Contains(t.CreatedById.Value)) ||
                    t.Assignees.Any(a => departmentUserIds.Contains(a.Id)))
                .Select(t => t.ProjectId)
                .Distinct()
                .ToListAsync();

            var projectIds = directlyRelatedProjectIds
                .Union(taskRelatedProjectIds)
                .Distinct()
                .ToList();

            var now = ServiceCore.Helpers.CairoTime.Now;
            var projects = _db.Projects.Where(p => projectIds.Contains(p.Id));
            var tasks = _db.ProjectTasks.Where(t => projectIds.Contains(t.ProjectId));

            return Json(new
            {
                departmentName = string.IsNullOrWhiteSpace(department) ? "My Department" : department,
                departmentUsersCount = departmentUserIds.Count,
                totalProjects = await projects.CountAsync(),
                activeProjects = await projects.CountAsync(p => p.Status == "Active" || p.Status == "In Progress"),
                totalTasks = await tasks.CountAsync(),
                overdueTasks = await tasks.CountAsync(t => t.Status != "Done" && t.Status != "Completed" && t.DueDate < now)
            });
        }

        [Authorize]
        public async Task<IActionResult> UserDashboard()
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int uid) ? uid : 0;

            var tickets = _db.Tickets.Where(t => t.RequesterId == userId);
            ViewBag.MyOpenTickets = await tickets.CountAsync(t => t.Status.Name != "Closed" && t.Status.Name != "Resolved");
            ViewBag.MyTotalTickets = await tickets.CountAsync();
            ViewBag.RecentTickets = await tickets.Include(t => t.Status).Include(t => t.Priority).OrderByDescending(t => t.CreatedAt).Take(5).ToListAsync();

            ViewBag.MyAssets = await _db.Assets.Where(a => a.UserId == userId).CountAsync();

            ViewBag.MyTasks = await _db.ProjectTasks
                .Include(t => t.Assignees)
                .Where(t => (t.Assignees.Any(u => u.Id == userId) || t.AssigneeId == userId) && t.Status != "Done" && t.Status != "Completed")
                .CountAsync();

            ViewBag.RecentSolutions = await _db.Solutions.Where(s => s.Status == "Published").OrderByDescending(s => s.CreatedAt).Take(5).ToListAsync();

            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> OnlineUsers()
        {
            var threshold = CairoTime.Now.AddMinutes(-5);
            var users = await _db.Users
                .AsNoTracking()
                .Where(u => u.IsActive && u.LastSeenAt != null && u.LastSeenAt >= threshold)
                .OrderByDescending(u => u.LastSeenAt)
                .Select(u => new ServiceCore.Models.OnlineUserSummary
                {
                    Name = u.Name,
                    Email = u.Email,
                    Role = u.Role,
                    Department = u.Department,
                    LastSeenAt = u.LastSeenAt!.Value
                })
                .ToListAsync();

            return View(users);
        }

        public IActionResult Privacy() => View();

        [HttpGet]
        public async Task<IActionResult> GetLiveMetrics(string? period, DateTime? startDate, DateTime? endDate)
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int uid) ? uid : 0;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;
            var isAdmin = role.Equals("Admin", StringComparison.OrdinalIgnoreCase) || role.Equals("Administrator", StringComparison.OrdinalIgnoreCase) || role.Equals("Manager", StringComparison.OrdinalIgnoreCase);

            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            int? locationId = HttpContext.ResolveEffectiveLocationId(user?.LocationId);

            try
            {
                var tickets = _db.Tickets.AsQueryable();
                if (locationId.HasValue)
                    tickets = tickets.Where(t => t.LocationId == locationId.Value);

                var today = CairoTime.Now.Date;
                var selectedPeriod = period?.Trim().ToLowerInvariant() ?? "30";
                DateTime? rangeStart = null;
                DateTime? rangeEndExclusive = null;
                if (selectedPeriod == "custom" && startDate.HasValue && endDate.HasValue && startDate.Value.Date <= endDate.Value.Date && endDate.Value.Date <= today)
                {
                    rangeStart = startDate.Value.Date;
                    rangeEndExclusive = endDate.Value.Date.AddDays(1);
                }
                else if (selectedPeriod != "all")
                {
                    var days = selectedPeriod switch
                    {
                        "7" => 7,
                        "60" => 60,
                        "90" => 90,
                        "365" => 365,
                        _ => 30
                    };
                    rangeStart = today.AddDays(-(days - 1));
                    rangeEndExclusive = today.AddDays(1);
                }
                if (rangeStart.HasValue && rangeEndExclusive.HasValue)
                    tickets = tickets.Where(t => t.CreatedAt >= rangeStart.Value && t.CreatedAt < rangeEndExclusive.Value);

                var total = await tickets.CountAsync();
                var open = await tickets.CountAsync(t => t.Status != null && t.Status.Name != "Closed" && t.Status.Name != "Resolved");
                var totalSla = await tickets.CountAsync(t => t.DueDate != null);
                var compliantClosed = await tickets.CountAsync(t => t.Status != null && (t.Status.Name == "Closed" || t.Status.Name == "Resolved") && t.ResolutionDate <= t.DueDate);
                var compliantOpen = await tickets.CountAsync(t => t.Status != null && (t.Status.Name != "Closed" && t.Status.Name != "Resolved") && ServiceCore.Helpers.CairoTime.Now <= t.DueDate);
                var sla = totalSla > 0 ? (double)(compliantClosed + compliantOpen) / totalSla * 100 : 100;

                return Json(new { totalTickets = total, openTickets = open, slaCompliance = sla.ToString("0.0") });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Live dashboard metrics error: {ex.Message}");
                return Json(new { totalTickets = 0, openTickets = 0, slaCompliance = "100.0" });
            }
        }

        [AllowAnonymous]
        [HttpPost]
        public IActionResult SetLanguage(string culture, string returnUrl)
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions { Expires = ServiceCore.Helpers.CairoTime.Now.AddYears(1) }
            );
            return LocalRedirect(returnUrl ?? "/");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            var ex = HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
            var model = new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
                ExceptionMessage = ex?.Error?.Message
            };
            return View(model);
        }
    }
}
