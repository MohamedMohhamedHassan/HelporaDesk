using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using System.Text;
using ServiceCore.Data;
using ServiceCore.Models;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly ServiceCoreDbContext _context;
        private readonly ServiceCore.Services.IPermissionService _permissionService;

        public ReportsController(ServiceCoreDbContext context, ServiceCore.Services.IPermissionService permissionService)
        {
            _context = context;
            _permissionService = permissionService;
        }

        public async Task<IActionResult> Index()
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;

            var currentUser = _context.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var now = ServiceCore.Helpers.CairoTime.Now;

            // 1. Ticket Stats & Aging
            var ticketQuery = _context.Tickets.Include(t => t.Status).Include(t => t.Priority).AsQueryable();
            if (userLocationId.HasValue)
            {
                ticketQuery = ticketQuery.Where(t => t.LocationId == userLocationId.Value);
            }
            var tickets = await ticketQuery.ToListAsync();
            var ticketStats = new
            {
                Total = tickets.Count,
                ByStatus = tickets.GroupBy(t => t.Status.Name).Select(g => new { Name = g.Key, Count = g.Count() }).ToList(),
                ByPriority = tickets.GroupBy(t => t.Priority.Name).Select(g => new { Name = g.Key, Count = g.Count() }).ToList(),
                ResolvedLast30Days = tickets.Count(t => t.Status.Name == "Closed" && t.ResolutionDate >= now.AddDays(-30)),
                // Aging: 0-24h, 1-3d, 3-7d, 7d+
                Aging = new {
                    Day1 = tickets.Count(t => t.Status.Name != "Closed" && (now - t.CreatedAt).TotalHours <= 24),
                    Day3 = tickets.Count(t => t.Status.Name != "Closed" && (now - t.CreatedAt).TotalDays > 1 && (now - t.CreatedAt).TotalDays <= 3),
                    Day7 = tickets.Count(t => t.Status.Name != "Closed" && (now - t.CreatedAt).TotalDays > 3 && (now - t.CreatedAt).TotalDays <= 7),
                    Older = tickets.Count(t => t.Status.Name != "Closed" && (now - t.CreatedAt).TotalDays > 7)
                }
            };

            // 2. Project Stats & Velocity (Tickets resolved in last 7 days)
            var last7Days = Enumerable.Range(0, 7).Select(i => now.Date.AddDays(-i)).OrderBy(d => d).ToList();
            var velocity = last7Days.Select(date => new {
                Date = date.ToString("MMM dd"),
                Count = tickets.Count(t => t.Status.Name == "Closed" && t.ResolutionDate?.Date == date)
            }).ToList();

            var projectQuery = _context.Projects.Include(p => p.Tasks).AsQueryable();
            if (userLocationId.HasValue)
            {
                projectQuery = projectQuery.Where(p => p.LocationId == userLocationId.Value);
            }
            var projects = await projectQuery.ToListAsync();
            var projectStats = projects.Select(p => new {
                Name = p.Name,
                Status = p.Status,
                TaskCount = p.Tasks?.Count ?? 0,
                CompletedTaskCount = p.Tasks?.Count(t => t.Status == "Done") ?? 0
            }).ToList();

            var assetQuery = _context.Assets.AsQueryable();
            if (userLocationId.HasValue)
            {
                assetQuery = assetQuery.Where(a => a.LocationId == userLocationId.Value);
            }

            var assetStats = new
            {
                TotalCount = await assetQuery.CountAsync(),
                TotalValue = await assetQuery.SumAsync(a => (double?)a.PurchaseCost) ?? 0,
                ByCategory = await assetQuery.GroupBy(a => a.Category.Name).Select(g => new { Name = g.Key, Count = g.Count() }).ToListAsync(),
                MaintenanceCount = await assetQuery.CountAsync(a => a.Status == "Under Maintenance")
            };

            var contractQuery = _context.Contracts.AsQueryable();
            if (userLocationId.HasValue)
            {
                contractQuery = contractQuery.Where(c => c.LocationId == userLocationId.Value);
            }

            var contractStats = new
            {
                TotalValue = await contractQuery.SumAsync(c => (double?)c.Value) ?? 0,
                ByStatus = await contractQuery.GroupBy(c => c.Status).Select(g => new { Name = g.Key, Count = g.Count() }).ToListAsync(),
                UpcomingExpirations = await contractQuery.CountAsync(c => c.EndDate <= now.AddDays(30) && c.EndDate >= now)
            };

            var userQuery = _context.Users.AsQueryable();
            if (userLocationId.HasValue)
            {
                userQuery = userQuery.Where(u => u.LocationId == userLocationId.Value);
            }

            var userWorkload = await userQuery
                .Select(u => new
                {
                    UserName = u.Name,
                    TicketCount = u.AssignedTickets.Count(t => t.Status.Name != "Closed"),
                    TaskCount = u.AssignedTasks.Count(t => t.Status != "Done")
                })
                .OrderByDescending(u => u.TicketCount + u.TaskCount)
                .Take(5)
                .ToListAsync();

            var solutionQuery = _context.Solutions.AsQueryable();
            if (userLocationId.HasValue)
            {
                solutionQuery = solutionQuery.Where(s => s.LocationId == userLocationId.Value);
            }

            var solutionStats = new
            {
                Total = await solutionQuery.CountAsync(),
                Published = await solutionQuery.CountAsync(s => s.Status == "Published"),
                TotalViews = await solutionQuery.SumAsync(s => s.Views),
                TopTopics = await solutionQuery.Include(s => s.Topic)
                    .GroupBy(s => s.Topic.Name)
                    .Select(g => new { Name = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .Take(3)
                    .ToListAsync()
            };

            var problemQuery = _context.Problems.AsQueryable();
            if (userLocationId.HasValue)
            {
                problemQuery = problemQuery.Where(p => p.LocationId == userLocationId.Value);
            }

            var problemStats = new
            {
                Total = await problemQuery.CountAsync(),
                Open = await problemQuery.CountAsync(p => p.Status != "Closed" && p.Status != "Resolved"),
                Resolved = await problemQuery.CountAsync(p => p.Status == "Closed" || p.Status == "Resolved"),
                KnownErrors = await problemQuery.CountAsync(p => p.Status == "Known Error"),
                WithRCA = await problemQuery.CountAsync(p => !string.IsNullOrEmpty(p.RootCause))
            };

            var changeQuery = _context.ChangeRequests.AsQueryable();
            if (userLocationId.HasValue)
            {
                changeQuery = changeQuery.Where(c => c.LocationId == userLocationId.Value);
            }

            var changeStats = new
            {
                Total = await changeQuery.CountAsync(),
                ByStatus = await changeQuery.GroupBy(c => c.Status).Select(g => new { Name = g.Key, Count = g.Count() }).ToListAsync(),
                ByRisk = await changeQuery.GroupBy(c => c.RiskLevel).Select(g => new { Name = g.Key, Count = g.Count() }).ToListAsync(),
                EmergencyCount = await changeQuery.CountAsync(c => c.Type == "Emergency"),
                ImplementationSuccessRate = await changeQuery.CountAsync() > 0 
                    ? (double)await changeQuery.CountAsync(c => c.Status == "Closed") / await changeQuery.CountAsync() * 100 
                    : 100
            };

            // 9. System Health Score (Modern Metric)
            // Logic: 
            // - Tickets: 100 - (OpenTickets * 2) [max 40%]
            // - Projects: (DoneTasks / TotalTasks * 100) [max 30%]
            // - Assets: (OperationalAssets / TotalAssets * 100) [max 30%]
            int openTickets = tickets.Count(t => t.Status.Name != "Closed");
            double ticketScore = Math.Max(0, 100 - (openTickets * 5)) * 0.4;
            
            var allTasks = await _context.ProjectTasks.CountAsync();
            var doneTasks = await _context.ProjectTasks.CountAsync(t => t.Status == "Done");
            double projectScore = (allTasks > 0 ? (double)doneTasks / allTasks * 100 : 100) * 0.3;

            var totalAssets = await _context.Assets.CountAsync();
            var brokenAssets = await _context.Assets.CountAsync(a => a.Status == "Under Maintenance" || a.Status == "Retired");
            double assetScore = (totalAssets > 0 ? (double)(totalAssets - brokenAssets) / totalAssets * 100 : 100) * 0.3;

            int healthScore = (int)(ticketScore + projectScore + assetScore);

            ViewBag.TicketStats = ticketStats;
            ViewBag.ProjectStats = projectStats;
            ViewBag.AssetStats = assetStats;
            ViewBag.ContractStats = contractStats;
            ViewBag.SolutionStats = solutionStats;
            ViewBag.ProblemStats = problemStats;
            ViewBag.ChangeStats = changeStats;
            ViewBag.HealthScore = healthScore;
            ViewBag.UserWorkload = userWorkload;
            ViewBag.Velocity = velocity;

            return View();
        }

        public async Task<IActionResult> ExportCsv(
            bool includeTickets = true, 
            bool includeProjects = true, 
            bool includeAssets = true, 
            bool includeContracts = true,
            bool includeSolutions = true,
            bool includeProblems = true,
            bool includeChanges = true)
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;

            var currentUser = _context.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            // --- AUDIT SYSTEM ---
            if (userId != 0) 
            {
                var logEntry = new ActivityLog
                {
                    Action = "Export/Print",
                    Description = "User exported the system metrics report to CSV.",
                    UserId = userId,
                    LocationId = userLocationId,
                    CreatedAt = ServiceCore.Helpers.CairoTime.Now
                };
                _context.ActivityLogs.Add(logEntry);
                await _context.SaveChangesAsync();
            }
            // --------------------

            var csv = new StringBuilder();
            var now = ServiceCore.Helpers.CairoTime.Now;

            // Tickets Section
            if (includeTickets)
            {
                var ticketQuery = _context.Tickets.Include(t => t.Status).Include(t => t.Priority).Include(t => t.Requester).AsQueryable();
                if (userLocationId.HasValue)
                {
                    ticketQuery = ticketQuery.Where(t => t.LocationId == userLocationId.Value);
                }
                var tickets = await ticketQuery.ToListAsync();
                csv.AppendLine("--- TICKETS ---");
                csv.AppendLine("ID,Subject,Status,Priority,Requester,Created At,Resolved At");
                foreach (var t in tickets)
                    csv.AppendLine($"{t.Id},\"{t.Subject.Replace("\"", "'")}\",{t.Status.Name},{t.Priority.Name},{t.Requester?.Name},\"{t.CreatedAt:yyyy-MM-dd HH:mm}\",\"{t.ResolutionDate?.ToString("yyyy-MM-dd HH:mm")}\"");
                csv.AppendLine();
            }

            // Projects Section
            if (includeProjects)
            {
                var projectQuery = _context.Projects.Include(p => p.Owner).AsQueryable();
                if (userLocationId.HasValue)
                {
                    projectQuery = projectQuery.Where(p => p.LocationId == userLocationId.Value);
                }
                var projects = await projectQuery.ToListAsync();
                csv.AppendLine("--- PROJECTS ---");
                csv.AppendLine("Name,Status,Owner,Start Date,End Date,Progress");
                foreach (var p in projects)
                {
                    var total = _context.ProjectTasks.Count(t => t.ProjectId == p.Id);
                    var done = _context.ProjectTasks.Count(t => t.ProjectId == p.Id && t.Status == "Done");
                    var progress = total > 0 ? (done * 100 / total) : 0;
                    csv.AppendLine($"\"{p.Name.Replace("\"", "'")}\",{p.Status},{p.Owner?.Name},{p.StartDate:yyyy-MM-dd},{p.EndDate:yyyy-MM-dd},{progress}%");
                }
                csv.AppendLine();
            }

            // Assets Section
            if (includeAssets)
            {
                var assetQuery = _context.Assets.Include(a => a.Category).AsQueryable();
                if (userLocationId.HasValue)
                {
                    assetQuery = assetQuery.Where(a => a.LocationId == userLocationId.Value);
                }
                var assets = await assetQuery.ToListAsync();
                csv.AppendLine("--- ASSETS ---");
                csv.AppendLine("Tag,Name,Category,Status,Purchase Cost,Purchase Date");
                foreach (var a in assets)
                    csv.AppendLine($"{a.Tag},\"{a.Name.Replace("\"", "'")}\",{a.Category?.Name},{a.Status},{a.PurchaseCost:F2},{a.PurchaseDate:yyyy-MM-dd}");
                csv.AppendLine();
            }

            // Contracts Section
            if (includeContracts)
            {
                var contractQuery = _context.Contracts.Include(c => c.Vendor).Include(c => c.ContractType).AsQueryable();
                if (userLocationId.HasValue)
                {
                    contractQuery = contractQuery.Where(c => c.LocationId == userLocationId.Value);
                }
                var contracts = await contractQuery.ToListAsync();
                csv.AppendLine("--- CONTRACTS ---");
                csv.AppendLine("Name,Vendor,Type,Value,Expiry Date");
                foreach (var c in contracts)
                    csv.AppendLine($"\"{c.Name.Replace("\"", "'")}\",{c.Vendor?.Name},{c.ContractType?.Name},\"{c.Value:C2}\",\"{c.EndDate:yyyy-MM-dd}\"");
                csv.AppendLine();
            }

            // Solutions Section
            if (includeSolutions)
            {
                var solutionQuery = _context.Solutions.Include(s => s.Topic).AsQueryable();
                if (userLocationId.HasValue)
                {
                    solutionQuery = solutionQuery.Where(s => s.LocationId == userLocationId.Value);
                }
                var solutions = await solutionQuery.ToListAsync();
                csv.AppendLine("--- KNOWLEDGE BASE ---");
                csv.AppendLine("Title,Topic,Status,Views,Created At");
                foreach (var s in solutions)
                    csv.AppendLine($"\"{s.Title.Replace("\"", "'")}\",{s.Topic?.Name},{s.Status},{s.Views},\"{s.CreatedAt:yyyy-MM-dd}\"");
                csv.AppendLine();
            }

            // Problems Section
            if (includeProblems)
            {
                var problemQuery = _context.Problems.AsQueryable();
                if (userLocationId.HasValue)
                {
                    problemQuery = problemQuery.Where(p => p.LocationId == userLocationId.Value);
                }
                var problems = await problemQuery.ToListAsync();
                csv.AppendLine("--- PROBLEMS ---");
                csv.AppendLine("ID,Title,Status,Priority,Created At,Root Cause Identified");
                foreach (var p in problems)
                    csv.AppendLine($"{p.Id},\"{p.Title.Replace("\"", "'")}\",{p.Status},{p.Priority},\"{p.CreatedAt:yyyy-MM-dd}\",\"{(!string.IsNullOrEmpty(p.RootCause) ? "Yes" : "No")}\"");
                csv.AppendLine();
            }

            // Changes Section
            if (includeChanges)
            {
                var changeQuery = _context.ChangeRequests.Include(c => c.RequestedBy).AsQueryable();
                if (userLocationId.HasValue)
                {
                    changeQuery = changeQuery.Where(c => c.LocationId == userLocationId.Value);
                }
                var changes = await changeQuery.ToListAsync();
                csv.AppendLine("--- CHANGES ---");
                csv.AppendLine("ID,Title,Status,Type,Risk,Requested By,Planned Start,Planned End");
                foreach (var c in changes)
                    csv.AppendLine($"{c.Id},\"{c.Title.Replace("\"", "'")}\",{c.Status},{c.Type},{c.RiskLevel},{c.RequestedBy?.Name},\"{c.PlannedStartDate:yyyy-MM-dd}\",\"{c.PlannedEndDate:yyyy-MM-dd}\"");
            }

            byte[] buffer = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            return File(buffer, "text/csv", $"ServiceCore_FullReport_{ServiceCore.Helpers.CairoTime.Now:yyyyMMdd_HHmm}.csv");
        }
        public async Task<IActionResult> TeamPerformance(int? uId = null, DateTime? startDate = null, DateTime? endDate = null)
        {
            if (!await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Reports_TeamPerformance)) return Forbid();

            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;

            var currentUser = _context.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var projectQuery = _context.Projects
                .Include(p => p.Tasks).ThenInclude(t => t.Assignees)
                .Include(p => p.Tasks).ThenInclude(t => t.Assignee)
                .Include(p => p.Tasks).ThenInclude(t => t.FollowUpMembers)
                .Include(p => p.Tasks).ThenInclude(t => t.ExecutiveMembers)
                .AsQueryable();

            if (userLocationId.HasValue) projectQuery = projectQuery.Where(p => p.LocationId == userLocationId.Value);
            var projects = await projectQuery.ToListAsync();
            var allTasks = projects.SelectMany(p => p.Tasks ?? new List<ProjectTask>()).ToList();

            // Apply Filters
            if (uId.HasValue)
            {
                allTasks = allTasks.Where(t => t.AssigneeId == uId.Value || (t.Assignees != null && t.Assignees.Any(a => a.Id == uId.Value)) || (t.FollowUpMembers != null && t.FollowUpMembers.Any(f => f.Id == uId.Value)) || (t.ExecutiveMembers != null && t.ExecutiveMembers.Any(e => e.Id == uId.Value))).ToList();
            }
            if (startDate.HasValue)
            {
                allTasks = allTasks.Where(t => t.DueDate.HasValue && t.DueDate.Value >= startDate.Value).ToList();
            }
            if (endDate.HasValue)
            {
                allTasks = allTasks.Where(t => t.DueDate.HasValue && t.DueDate.Value <= endDate.Value.AddDays(1)).ToList();
            }

            var currentCairoTime = ServiceCore.Helpers.CairoTime.Now;

            int totalProjects = projects.Count;
            int totalTasks = allTasks.Count;
            int completedTasks = allTasks.Count(t => t.Status == "Done");
            int inProgressTasks = allTasks.Count(t => t.Status == "In Progress");
            int delayedTasks = allTasks.Count(t => t.DueDate.HasValue && t.DueDate.Value.Date < currentCairoTime.Date && t.Status != "Done");
            
            double completionRate = totalTasks > 0 ? ((double)completedTasks / totalTasks) * 100 : 0;

            // Project Progress (filtered tasks)
            var projectProgress = projects.Select(p => {
                var pTasks = allTasks.Where(t => t.ProjectId == p.Id).ToList();
                return new {
                    Name = p.Name,
                    TotalTasks = pTasks.Count,
                    Completed = pTasks.Count(t => t.Status == "Done"),
                    ProgressPercentage = pTasks.Count > 0 ? (int)(((double)pTasks.Count(t => t.Status == "Done") / pTasks.Count) * 100) : 0,
                    Status = p.Status
                };
            }).Where(p => p.TotalTasks > 0 || !uId.HasValue).ToList(); // If filtering by user, only show projects they have tasks in

            // Team Performance
            var usersQuery = _context.Users.AsNoTracking().AsQueryable();
            if (userLocationId.HasValue) usersQuery = usersQuery.Where(u => u.LocationId == userLocationId.Value);
            var users = await usersQuery.ToListAsync();

            var teamPerformance = users.Select(u => {
                var userTasks = allTasks.Where(t => t.AssigneeId == u.Id || (t.Assignees != null && t.Assignees.Any(a => a.Id == u.Id)) || (t.FollowUpMembers != null && t.FollowUpMembers.Any(f => f.Id == u.Id)) || (t.ExecutiveMembers != null && t.ExecutiveMembers.Any(e => e.Id == u.Id))).ToList();
                var tCount = userTasks.Count;
                var tComp = userTasks.Count(t => t.Status == "Done");
                var tProg = userTasks.Count(t => t.Status == "In Progress");
                var tDel = userTasks.Count(t => t.DueDate.HasValue && t.DueDate.Value.Date < currentCairoTime.Date && t.Status != "Done");
                return new {
                    Name = u.Name,
                    TasksAssigned = tCount,
                    Completed = tComp,
                    InProgress = tProg,
                    Delayed = tDel,
                    CompletionPercent = tCount > 0 ? (int)(((double)tComp / tCount) * 100) : 0
                };
            }).Where(t => t.TasksAssigned > 0)
              .OrderByDescending(t => t.CompletionPercent)
              .ToList();

            ViewBag.TotalProjects = totalProjects;
            ViewBag.TotalTasks = totalTasks;
            ViewBag.CompletedTasks = completedTasks;
            ViewBag.InProgressTasks = inProgressTasks;
            ViewBag.DelayedTasks = delayedTasks;
            ViewBag.CompletionRate = Math.Round(completionRate, 2);
            ViewBag.ProjectProgress = projectProgress;
            ViewBag.TeamPerformance = teamPerformance;
            
            // For filters
            ViewBag.Users = users;
            ViewBag.SelectedUserId = uId;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            return View();
        }

        public async Task<IActionResult> ExportTeamPerformanceCsv(int? uId = null, DateTime? startDate = null, DateTime? endDate = null)
        {
            if (!await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Reports_TeamPerformance)) return Forbid();

            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;
            int userId = int.TryParse(userIdString, out int id) ? id : 0;

            var currentUser = _context.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            // --- AUDIT SYSTEM ---
            if (userId != 0) 
            {
                var logEntry = new ActivityLog
                {
                    Action = "Export/Print",
                    Description = "User exported Team Performance Report to CSV.",
                    UserId = userId,
                    LocationId = userLocationId,
                    CreatedAt = ServiceCore.Helpers.CairoTime.Now
                };
                _context.ActivityLogs.Add(logEntry);
                await _context.SaveChangesAsync();
            }

            var projectQuery = _context.Projects
                .Include(p => p.Tasks).ThenInclude(t => t.Assignees)
                .Include(p => p.Tasks).ThenInclude(t => t.Assignee)
                .Include(p => p.Tasks).ThenInclude(t => t.FollowUpMembers)
                .Include(p => p.Tasks).ThenInclude(t => t.ExecutiveMembers)
                .AsQueryable();

            if (userLocationId.HasValue) projectQuery = projectQuery.Where(p => p.LocationId == userLocationId.Value);
            var projects = await projectQuery.ToListAsync();
            var allTasks = projects.SelectMany(p => p.Tasks ?? new List<ProjectTask>()).ToList();

            // Apply Filters
            if (uId.HasValue)
            {
                allTasks = allTasks.Where(t => t.AssigneeId == uId.Value || (t.Assignees != null && t.Assignees.Any(a => a.Id == uId.Value)) || (t.FollowUpMembers != null && t.FollowUpMembers.Any(f => f.Id == uId.Value)) || (t.ExecutiveMembers != null && t.ExecutiveMembers.Any(e => e.Id == uId.Value))).ToList();
            }
            if (startDate.HasValue)
            {
                allTasks = allTasks.Where(t => t.DueDate.HasValue && t.DueDate.Value >= startDate.Value).ToList();
            }
            if (endDate.HasValue)
            {
                allTasks = allTasks.Where(t => t.DueDate.HasValue && t.DueDate.Value <= endDate.Value.AddDays(1)).ToList();
            }

            var currentCairoTime = ServiceCore.Helpers.CairoTime.Now;

            var usersQuery = _context.Users.AsQueryable();
            if (userLocationId.HasValue) usersQuery = usersQuery.Where(u => u.LocationId == userLocationId.Value);
            var users = await usersQuery.ToListAsync();

            var csv = new StringBuilder();
            csv.AppendLine("--- TEAM PERFORMANCE SUMMARY ---");
            csv.AppendLine("Total Projects,Total Tasks,Completed Tasks,In Progress,Delayed,Overall Completion Rate");
            int totalProjects = projects.Count;
            int totalTasks = allTasks.Count;
            int completedTasks = allTasks.Count(t => t.Status == "Done");
            int inProgressTasks = allTasks.Count(t => t.Status == "In Progress");
            int delayedTasks = allTasks.Count(t => t.DueDate.HasValue && t.DueDate.Value.Date < currentCairoTime.Date && t.Status != "Done");
            double completionRate = totalTasks > 0 ? ((double)completedTasks / totalTasks) * 100 : 0;
            csv.AppendLine($"{totalProjects},{totalTasks},{completedTasks},{inProgressTasks},{delayedTasks},\"{Math.Round(completionRate, 2)}%\"");
            csv.AppendLine();

            csv.AppendLine("--- TEAM MEMBER PERFORMANCE ---");
            csv.AppendLine("Team Member,Tasks Assigned,Completed,In Progress,Delayed,Completion %");
            var teamPerformance = users.Select(u => {
                var userTasks = allTasks.Where(t => t.AssigneeId == u.Id || (t.Assignees != null && t.Assignees.Any(a => a.Id == u.Id)) || (t.FollowUpMembers != null && t.FollowUpMembers.Any(f => f.Id == u.Id)) || (t.ExecutiveMembers != null && t.ExecutiveMembers.Any(e => e.Id == u.Id))).ToList();
                var tCount = userTasks.Count;
                var tComp = userTasks.Count(t => t.Status == "Done");
                var tProg = userTasks.Count(t => t.Status == "In Progress");
                var tDel = userTasks.Count(t => t.DueDate.HasValue && t.DueDate.Value.Date < currentCairoTime.Date && t.Status != "Done");
                return new {
                    Name = u.Name,
                    TasksAssigned = tCount,
                    Completed = tComp,
                    InProgress = tProg,
                    Delayed = tDel,
                    CompletionPercent = tCount > 0 ? (int)(((double)tComp / tCount) * 100) : 0
                };
            }).Where(t => t.TasksAssigned > 0).OrderByDescending(t => t.CompletionPercent).ToList();

            foreach (var t in teamPerformance)
                csv.AppendLine($"\"{t.Name.Replace("\"", "'")}\",{t.TasksAssigned},{t.Completed},{t.InProgress},{t.Delayed},\"{t.CompletionPercent}%\"");

            csv.AppendLine();
            csv.AppendLine("--- PROJECT PROGRESS ---");
            csv.AppendLine("Project Name,Total Tasks,Completed,Progress %,Status");
            foreach (var p in projects)
            {
                int pTotal = p.Tasks?.Count ?? 0;
                int pComp = p.Tasks?.Count(t => t.Status == "Done") ?? 0;
                int pProg = pTotal > 0 ? (int)(((double)pComp / pTotal) * 100) : 0;
                csv.AppendLine($"\"{p.Name.Replace("\"", "'")}\",{pTotal},{pComp},\"{pProg}%\",{p.Status}");
            }

            byte[] buffer = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            return File(buffer, "text/csv", $"TeamPerformanceReport_{ServiceCore.Helpers.CairoTime.Now:yyyyMMdd_HHmm}.csv");
        }
    }
}

