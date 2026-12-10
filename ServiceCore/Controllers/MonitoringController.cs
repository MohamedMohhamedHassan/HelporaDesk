using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;
using ServiceCore.Services;
using System.Linq;
using System.Threading.Tasks;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class MonitoringController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly IPermissionService _permissionService;

        public MonitoringController(ServiceCoreDbContext db, IPermissionService permissionService)
        {
            _db = db;
            _permissionService = permissionService;
        }

        public async Task<IActionResult> Index()
        {
            if (!await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Monitoring_View))
                return View("AccessDenied");

            var agents = await _db.MonitoringAgents
                .Include(a => a.HelporaUser)
                .Include(a => a.Assets).ThenInclude(asg => asg.User)
                .OrderByDescending(a => a.LastPing)
                .ToListAsync();

            var now = DateTime.UtcNow;
            var yesterday = now.AddDays(-1);
            var lastHour = now.AddHours(-1);

            // Calculate Activity Rates for each agent
            var hourLogs = await _db.MonitoringLogs
                .Where(l => l.Timestamp > lastHour)
                .ToListAsync();

            var activityRates = new Dictionary<int, int>();
            foreach (var agent in agents)
            {
                var count = hourLogs.Count(l => l.AgentId == agent.Id && (l.LogType == "Pulse" || l.LogType == "Window"));
                // 3 Pulse/Logs per minute is 100% active
                var rate = (int)System.Math.Min(100, (count / 120.0) * 100);
                activityRates[agent.Id] = rate;
            }
            ViewBag.ActivityRates = activityRates;

            // 1. Timeline Data (Activity per hour)
            // Use ToList first to ensure GroupBy works reliably for all providers
            var rawLogs = await _db.MonitoringLogs
                .Where(l => l.Timestamp > yesterday)
                .Select(l => l.Timestamp)
                .ToListAsync();

            var timeline = rawLogs
                .GroupBy(t => t.Hour)
                .Select(g => new { Hour = g.Key, Count = g.Count() })
                .OrderBy(g => g.Hour)
                .ToList();
            ViewBag.TimelineData = timeline;

            // 2. App & Site Analytics (Aggregated from Window titles)
            var windowLogs = await _db.MonitoringLogs
                .Where(l => l.LogType == "Window" && l.Timestamp > yesterday)
                .ToListAsync();

            var topApps = windowLogs
                .GroupBy(l => {
                    var c = l.Content.ToLower();
                    if (c.Contains("code") || c.Contains("vs")) return "VS Code";
                    if (c.Contains("chrome") || c.Contains("browser") || c.Contains("edge")) return "Web Browser";
                    if (c.Contains("teams") || c.Contains("slack")) return "Communication";
                    if (c.Contains("excel") || c.Contains("word") || c.Contains("office")) return "Office";
                    return "Other Apps";
                })
                .OrderByDescending(g => g.Count())
                .Take(5)
                .ToDictionary(g => g.Key, g => g.Count());
            ViewBag.TopApps = topApps;

            var topSites = windowLogs
                .Where(l => l.Content.Contains(" - "))
                .GroupBy(l => {
                    var parts = l.Content.Split(" - ");
                    var site = parts.Last().Trim();
                    if (site.Contains("Google")) return "Google";
                    if (site.Contains("GitHub")) return "GitHub";
                    if (site.Contains("Microsoft")) return "M365";
                    if (site.Contains("YouTube") || site.Contains("Facebook")) return "Social Media";
                    return site.Length > 15 ? "Enterprise Tools" : site;
                })
                .OrderByDescending(g => g.Count())
                .Take(5)
                .ToDictionary(g => g.Key, g => g.Count());
            ViewBag.TopSites = topSites;

            // 3. Behavior Violations
            var violations = await _db.MonitoringLogs
                .Where(l => l.LogType == "Alert")
                .OrderByDescending(l => l.Timestamp)
                .Take(5)
                .ToListAsync();
            ViewBag.Violations = violations;

            ViewBag.ActiveCount = agents.Count(a => a.LastPing > DateTime.UtcNow.AddMinutes(-5));
            return View(agents);
        }

        public async Task<IActionResult> Details(int id)
        {
            if (!await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Monitoring_View))
                return View("AccessDenied");

            var agent = await _db.MonitoringAgents
                .Include(a => a.HelporaUser)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (agent == null) return NotFound();

            var recentLogs = await _db.MonitoringLogs
                .Where(l => l.AgentId == id)
                .OrderByDescending(l => l.Timestamp)
                .Take(100)
                .ToListAsync();

            ViewBag.Logs = recentLogs;
            return View(agent);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAgent(int id)
        {
            if (!await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Monitoring_Manage))
                return View("AccessDenied");

            var agent = await _db.MonitoringAgents.FindAsync(id);
            if (agent != null)
            {
                _db.MonitoringAgents.Remove(agent);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Configuration()
        {
            if (!await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Monitoring_Manage))
                return View("AccessDenied");

            var settings = await _db.Settings.Where(s => s.Key.StartsWith("Monitoring_")).ToDictionaryAsync(s => s.Key, s => s.Value);
            return View(settings);
        }

        [HttpPost]
        public async Task<IActionResult> SaveConfiguration(Dictionary<string, string> settings)
        {
            if (!await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Monitoring_Manage))
                return View("AccessDenied");

            foreach (var item in settings)
            {
                var existing = await _db.Settings.FirstOrDefaultAsync(s => s.Key == item.Key);
                if (existing != null)
                {
                    existing.Value = item.Value;
                }
                else
                {
                    _db.Settings.Add(new Setting { Key = item.Key, Value = item.Value });
                }
            }
            await _db.SaveChangesAsync();
            TempData["Success"] = "Security Policy updated successfully.";
            return RedirectToAction(nameof(Configuration));
        }

        public async Task<IActionResult> AIUsage()
        {
            if (!await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Monitoring_View))
                return View("AccessDenied");

            var yesterday = DateTime.UtcNow.AddDays(-1);
            
            // Fetch AI-related logs using the dedicated telemetry type
            var aiLogs = await _db.MonitoringLogs
                .Include(l => l.Agent)
                    .ThenInclude(a => a.HelporaUser)
                .Where(l => l.LogType == "AI_Usage" && l.Timestamp > yesterday)
                .OrderByDescending(l => l.Timestamp)
                .ToListAsync();

            var aiStats = aiLogs
                .GroupBy(l => {
                    var c = l.Content.ToLower();
                    if (c.Contains("chatgpt")) return "ChatGPT";
                    if (c.Contains("claude")) return "Claude";
                    if (c.Contains("gemini")) return "Gemini";
                    if (c.Contains("copilot")) return "Copilot";
                    if (c.Contains("midjourney")) return "Midjourney";
                    if (c.Contains("perplexity")) return "Perplexity";
                    return "Other AI";
                })
                .ToDictionary(g => g.Key, g => g.Count());

            var agentStats = aiLogs
                .GroupBy(l => l.Agent)
                .Select(g => new { 
                    Agent = g.Key, 
                    Count = g.Count(),
                    LastSeen = g.Max(l => l.Timestamp)
                })
                .OrderByDescending(x => x.Count)
                .ToList();

            ViewBag.AIStats = aiStats;
            ViewBag.TotalAIEvents = aiLogs.Count;
            ViewBag.AgentStats = agentStats;
            
            return View(aiLogs);
        }

        public async Task<IActionResult> AppsAndSites()
        {
            if (!await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Monitoring_View))
                return View("AccessDenied");

            var agents = await _db.MonitoringAgents.ToListAsync();
            return View(agents);
        }

        public async Task<IActionResult> Alerts(int? agentId, DateTime? dateFrom, DateTime? dateTo)
        {
            if (!await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Monitoring_View))
                return View("AccessDenied");

            var query = _db.MonitoringLogs
                .Include(l => l.Agent)
                .AsQueryable();

            if (agentId.HasValue)
                query = query.Where(l => l.AgentId == agentId.Value);

            if (dateFrom.HasValue)
                query = query.Where(l => l.Timestamp >= dateFrom.Value);

            if (dateTo.HasValue)
                query = query.Where(l => l.Timestamp <= dateTo.Value);

            var logs = await query
                .OrderByDescending(l => l.Timestamp)
                .Take(200)
                .ToListAsync();

            ViewBag.Agents = await _db.MonitoringAgents.ToListAsync();
            ViewBag.SelectedAgentId = agentId;
            ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
            ViewBag.DateTo = dateTo?.ToString("yyyy-MM-dd");

            return View(logs);
        }
    }
}
