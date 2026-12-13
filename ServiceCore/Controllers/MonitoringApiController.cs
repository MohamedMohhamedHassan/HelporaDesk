using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;
using System.Text.Json;
using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.SignalR;
using ServiceCore.Hubs;

namespace ServiceCore.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class MonitoringApiController : ControllerBase
    {
        [HttpPost("notify_watch")]
        public async Task<IActionResult> NotifyWatch([FromQuery] int agentId)
        {
            var agent = await _db.MonitoringAgents.FindAsync(agentId);
            if (agent == null) return NotFound();

            string agentIdStr = agentId.ToString();
            Hubs.MonitoringHub.WatcherCounts.AddOrUpdate(agentIdStr, 1, (k, v) => Math.Max(v, 1));

            var queue = Hubs.MonitoringHub.AgentCommands.GetOrAdd(agentIdStr, _ => new System.Collections.Concurrent.ConcurrentQueue<Hubs.RemoteCommand>());
            queue.Enqueue(new Hubs.RemoteCommand { Type = "start_stream", Data = "" });

            System.Console.WriteLine($"[NOTIFY] Sent start_stream to agent {agentId}");
            return Ok(new { status = "notified" });
        }

        [HttpPost("notify_unwatch")]
        public async Task<IActionResult> NotifyUnwatch([FromQuery] int agentId)
        {
            string agentIdStr = agentId.ToString();
            Hubs.MonitoringHub.WatcherCounts.AddOrUpdate(agentIdStr, 0, (k, v) => Math.Max(0, v - 1));
            System.Console.WriteLine($"[NOTIFY] Viewer left agent {agentId}");
            return Ok(new { status = "unwatched" });
        }

        [HttpGet("debug/watchers")]
        [Authorize(Roles = "Admin")]
        public IActionResult GetWatchers()
        {
            return Ok(Hubs.MonitoringHub.WatcherCounts);
        }

        [HttpGet("debug/forcejoin")]
        [Authorize(Roles = "Admin")]
        public IActionResult ForceJoin(string id)
        {
            Hubs.MonitoringHub.WatcherCounts.AddOrUpdate(id, 1, (k, v) => v + 1);
            return Ok(Hubs.MonitoringHub.WatcherCounts);
        }

        [HttpGet("debug/testrelay")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> TestHubRelay(string id)
        {
            await _hub.Clients.Group($"Agent_{id}").SendAsync("ReceiveFrame", "BASE64_TEST_DATA_HEARTBEAT");
            return Ok($"Message sent to Agent_{id}");
        }

        [HttpGet("debug/broadcast")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> BroadcastTest(string msg)
        {
            await _hub.Clients.All.SendAsync("ReceiveFrame", "BROADCAST_TEST_" + msg);
            return Ok("Broadcast sent to all clients");
        }

        [HttpGet("debug/listagents")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ListAgents()
        {
            var agents = await _db.MonitoringAgents.Select(a => new { a.Id, a.DeviceName, a.SystemUser, a.LastPing, a.Version }).ToListAsync();
            return Ok(agents);
        }

        // POST: api/MonitoringApi/screenshot_json
        [HttpPost("screenshot_json")]
        [AllowAnonymous]
        public async Task<IActionResult> UploadScreenshotJson([FromBody] ScreenshotJsonModel model)
        {
            var agent = await _db.MonitoringAgents.AsNoTracking().FirstOrDefaultAsync(a => a.AuthKey == model.AuthKey);
            if (agent == null) return Unauthorized();

            if (!Hubs.MonitoringHub.IsWatched(agent.Id.ToString()))
                return Ok(new { status = "not_watched" });

            System.Console.WriteLine($"[STREAM-JSON] Relaying {model.Base64Frame.Length} bytes to Agent_{agent.Id}");
            await _hub.Clients.Group($"Agent_{agent.Id}").SendAsync("ReceiveFrame", model.Base64Frame);
            
            return Ok(new { status = "success" });
        }

        public class ScreenshotJsonModel
        {
            public string AuthKey { get; set; } = string.Empty;
            public string Base64Frame { get; set; } = string.Empty;
        }

        private readonly ServiceCoreDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly IHubContext<MonitoringHub> _hub;
        private readonly IConfiguration _configuration;

        public MonitoringApiController(ServiceCoreDbContext db, IWebHostEnvironment env, IHubContext<MonitoringHub> hub, IConfiguration configuration)
        {
            _db = db;
            _env = env;
            _hub = hub;
            _configuration = configuration;
        }

        // POST: api/MonitoringApi/ping
        [HttpPost("ping")]
        [AllowAnonymous]
        public async Task<IActionResult> Ping([FromBody] AgentPingModel model)
        {
            var enrollmentKey = _configuration["Monitoring:AgentEnrollmentKey"];
            var suppliedKey = Request.Headers["X-Agent-Enrollment-Key"].ToString();
            if (string.IsNullOrWhiteSpace(enrollmentKey)
                || string.IsNullOrWhiteSpace(suppliedKey)
                || !CryptographicOperations.FixedTimeEquals(
                    System.Text.Encoding.UTF8.GetBytes(enrollmentKey),
                    System.Text.Encoding.UTF8.GetBytes(suppliedKey)))
                return Unauthorized();

            var agent = await _db.MonitoringAgents.FirstOrDefaultAsync(a => a.DeviceName == model.DeviceName && a.SystemUser == model.SystemUser);

            if (agent == null)
            {
                // Auto-register new agent (for demo purposes, usually we want manual approval)
                agent = new MonitoringAgent
                {
                    DeviceName = model.DeviceName,
                    SystemUser = model.SystemUser,
                    IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                    OsPlatform = model.OsPlatform ?? "Unknown",
                    LastPing = DateTime.UtcNow,
                    Version = model.Version
                };
                _db.MonitoringAgents.Add(agent);
            }
            else
            {
                agent.LastPing = DateTime.UtcNow;
                agent.IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString();
                agent.Version = model.Version;
                // Rely on EF Core change tracking for modified properties only
            }

            await _db.SaveChangesAsync();

            return Ok(new { 
                status = "success", 
                agentId = agent.Id, 
                authKey = agent.AuthKey,
                latestVersion = "1.9.0", 
                updateUrl = $"{Request.Scheme}://{Request.Host}/downloads/agent-v190.exe",
                isWatched = Hubs.MonitoringHub.IsWatched(agent.Id.ToString())
            });
        }

        // POST: api/MonitoringApi/log
        [HttpPost("log")]
        [AllowAnonymous]
        public async Task<IActionResult> Log([FromBody] AgentLogModel model)
        {
            var agent = await _db.MonitoringAgents.AsNoTracking().FirstOrDefaultAsync(a => a.AuthKey == model.AuthKey);
            if (agent == null) return Unauthorized();

            // Check if we should ignore alerts based on policy
            if (model.LogType == "Alert" || model.Severity == "Violation")
            {
                var policy = await _db.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == "Monitoring_AlertOnBlocked");
                if (policy != null && policy.Value == "false")
                {
                    // Optionally still log it, but change severity or log type
                    model.LogType = "SuppressedAlert";
                }
            }

            var log = new MonitoringLog
            {
                AgentId = agent.Id,
                Timestamp = DateTime.UtcNow,
                LogType = model.LogType,
                Content = model.Content,
                Severity = model.Severity ?? "Info",
                Metadata = model.Metadata
            };

            _db.MonitoringLogs.Add(log);
            await _db.SaveChangesAsync();

            return Ok(new { status = "success" });
        }

        // POST: api/MonitoringApi/telemetry
        [HttpPost("telemetry")]
        [AllowAnonymous]
        public async Task<IActionResult> Telemetry([FromBody] JsonElement model)
        {
            var authKey = model.GetProperty("AuthKey").GetString();
            var agent = await _db.MonitoringAgents.FirstOrDefaultAsync(a => a.AuthKey == authKey);
            if (agent == null) return Unauthorized();

            agent.LatestStateJson = model.GetProperty("Data").GetRawText();
            agent.LastPing = DateTime.UtcNow;
            
            // Rely on EF Core change tracking for modified properties only
            await _db.SaveChangesAsync();

            return Ok(new { status = "success" });
        }

        // POST: api/MonitoringApi/screenshot
        [HttpPost("screenshot")]
        [AllowAnonymous]
        public async Task<IActionResult> UploadScreenshot()
        {
            var authKey = Request.Headers["X-Auth-Key"].ToString();
            var agent = await _db.MonitoringAgents.AsNoTracking().FirstOrDefaultAsync(a => a.AuthKey == authKey);
            if (agent == null) return Unauthorized();

            var file = Request.Form.Files.FirstOrDefault();
            if (file == null) return BadRequest("No file uploaded");

            using (var ms = new MemoryStream())
            {
                await file.CopyToAsync(ms);
                var base64 = Convert.ToBase64String(ms.ToArray());
                // Relay to SignalR Hub without saving to disk!
                await _hub.Clients.Group($"Agent_{agent.Id}").SendAsync("ReceiveFrame", base64);
            }

            return Ok(new { status = "streamed" });
        }

        [HttpPost("file_explorer_response")]
        [AllowAnonymous]
        public async Task<IActionResult> FileExplorerResponse([FromBody] JsonElement model)
        {
            try
            {
                var authKey = model.GetProperty("AuthKey").GetString();
                var agent = await _db.MonitoringAgents.AsNoTracking().FirstOrDefaultAsync(a => a.AuthKey == authKey);
                if (agent == null) return Unauthorized();

                var data = model.GetProperty("Data").GetRawText();
                System.Console.WriteLine($"[FILE-EXPLORER] Received response from Agent_{agent.Id}: {data.Length} bytes");
                // Relay to SignalR Hub
                await _hub.Clients.Group($"Agent_{agent.Id}").SendAsync("ReceiveFiles", data);
                return Ok(new { status = "success" });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        public class AgentPingModel
        {
            public string DeviceName { get; set; } = string.Empty;
            public string SystemUser { get; set; } = string.Empty;
            public string? OsPlatform { get; set; }
            public string? Version { get; set; }
        }

        public class AgentLogModel
        {
            public string AuthKey { get; set; } = string.Empty;
            public string LogType { get; set; } = "General";
            public string Content { get; set; } = string.Empty;
            public string? Severity { get; set; }
            public string? Metadata { get; set; }
        }
        [HttpGet("commands")]
        [AllowAnonymous]
        public async Task<IActionResult> GetCommands(string authKey)
        {
            var agent = await _db.MonitoringAgents.AsNoTracking().FirstOrDefaultAsync(a => a.AuthKey == authKey);
            if (agent == null) return Unauthorized();

            string agentIdStr = agent.Id.ToString();
            var queue = ServiceCore.Hubs.MonitoringHub.AgentCommands.GetOrAdd(agentIdStr, _ => new System.Collections.Concurrent.ConcurrentQueue<ServiceCore.Hubs.RemoteCommand>());

            // Long Polling: Wait for up to 25 seconds for a command
            for (int i = 0; i < 50; i++) // 50 * 500ms = 25s
            {
                if (queue.TryDequeue(out var cmd))
                {
                    var cmds = new List<ServiceCore.Hubs.RemoteCommand> { cmd };
                    while (queue.TryDequeue(out var extraCmd))
                    {
                        cmds.Add(extraCmd);
                    }
                    return Ok(cmds);
                }
                await Task.Delay(500);
            }

            return Ok(new List<ServiceCore.Hubs.RemoteCommand>()); // Return empty list after timeout
        }
    }
}
