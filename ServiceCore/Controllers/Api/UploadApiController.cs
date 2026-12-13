using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ServiceCore.Data;
using ServiceCore.Models;
using ServiceCore.Services;

namespace ServiceCore.Controllers.Api
{
    [Route("api/upload")]
    [ApiController]
    [Authorize]
    [DisableRateLimiting]
    public class UploadApiController : ControllerBase
    {
        private readonly ServiceCoreDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ServiceCore.Services.IEmailService _emailService;
        private readonly string _tempBasePath;
        private readonly string _fallbackTempBasePath;
        private readonly string _sharedUploadBasePath;
        private readonly string? _nodeSharePath;

        public UploadApiController(ServiceCoreDbContext context, IWebHostEnvironment env, IConfiguration config, ServiceCore.Services.IEmailService emailService)
        {
            _context = context;
            _env = env;
            _emailService = emailService;
            _tempBasePath = config.GetValue<string>("Storage:TempPath") ?? string.Empty;
            if (string.IsNullOrEmpty(_tempBasePath))
            {
                _tempBasePath = Path.Combine(_env.WebRootPath, "UploadTemp");
            }

            _fallbackTempBasePath = Path.Combine(_env.WebRootPath, "UploadTemp");
            _nodeSharePath = config.GetValue<string>("Storage:NodeSharePath");

            var sharedPath = config.GetValue<string>("Storage:SharedPath");
            _sharedUploadBasePath = !string.IsNullOrWhiteSpace(sharedPath)
                ? Path.Combine(sharedPath, "uploads")
                : Path.Combine(_env.WebRootPath, "uploads");
        }

        public class InitUploadRequest
        {
            public string FileName { get; set; } = string.Empty;
            public long TotalSize { get; set; }
            public int TotalChunks { get; set; }
            public int TaskId { get; set; }
        }

        [HttpPost("init")]
        public async Task<IActionResult> InitUpload([FromBody] InitUploadRequest request)
        {
            try
            {
                if (!TryGetCurrentUserId(out var userId)
                    || string.IsNullOrWhiteSpace(request.FileName)
                    || request.TotalSize <= 0
                    || request.TotalSize > 500L * 1024 * 1024
                    || request.TotalChunks <= 0
                    || request.TotalChunks > 5000)
                    return BadRequest("Invalid upload parameters.");
                if (!FileUploadSecurity.IsAllowedExtension(request.FileName))
                    return BadRequest("This file type is not allowed.");

                var task = await _context.ProjectTasks
                    .Include(t => t.Project)
                    .FirstOrDefaultAsync(t => t.Id == request.TaskId);
                if (task == null) return NotFound($"Task {request.TaskId} not found.");
                if (!CanAccessTask(task, userId)) return NotFound();

                // Create session
                var session = new TaskUploadSession
                {
                    FileName = request.FileName,
                    FileExtension = Path.GetExtension(request.FileName).TrimStart('.'),
                    TotalSize = request.TotalSize,
                    TotalChunks = request.TotalChunks,
                    ProjectTaskId = request.TaskId,
                    UserId = userId,
                    Status = "Uploading",
                    CreatedAt = ServiceCore.Helpers.CairoTime.Now
                };

                session.TempPath = CreateUploadSessionDirectory(session.Id);

                _context.TaskUploadSessions.Add(session);

                // Create placeholder attachment record
                var attachment = new Attachment
                {
                    FileName = request.FileName,
                    FileSize = request.TotalSize,
                    Status = "Uploading",
                    UploadSessionId = session.Id,
                    ProjectTaskId = request.TaskId,
                    UserId = userId,
                    UploadedAt = ServiceCore.Helpers.CairoTime.Now
                };

                _context.Attachments.Add(attachment);
                await _context.SaveChangesAsync();

                return Ok(new { uploadId = session.Id });
            }
            catch (Exception)
            {
                return StatusCode(500, "Upload initialization failed.");
            }
        }

        private string CreateUploadSessionDirectory(string sessionId)
        {
            foreach (var basePath in new[] { _tempBasePath, _fallbackTempBasePath }.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    var sessionPath = Path.Combine(basePath, sessionId);
                    Directory.CreateDirectory(sessionPath);

                    var probe = Path.Combine(sessionPath, ".write-test");
                    System.IO.File.WriteAllText(probe, "ok");
                    System.IO.File.Delete(probe);

                    return ToSharedNodePath(sessionPath);
                }
                catch (UnauthorizedAccessException)
                {
                }
                catch (IOException)
                {
                }
            }

            throw new UnauthorizedAccessException($"No writable upload temp path is available. Checked '{_tempBasePath}' and '{_fallbackTempBasePath}'.");
        }

        private string ToSharedNodePath(string path)
        {
            if (string.IsNullOrWhiteSpace(_nodeSharePath) || path.StartsWith(@"\\", StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }

            var webRoot = _env.WebRootPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!path.StartsWith(webRoot, StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }

            var relative = path.Substring(webRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return Path.Combine(_nodeSharePath, "wwwroot", relative);
        }

        private string ToLocalNodePath(string path)
        {
            if (string.IsNullOrWhiteSpace(_nodeSharePath)
                || string.IsNullOrWhiteSpace(path)
                || !path.StartsWith(_nodeSharePath, StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }

            var relative = path.Substring(_nodeSharePath.Length)
                .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            if (relative.StartsWith("wwwroot", StringComparison.OrdinalIgnoreCase))
            {
                relative = relative.Substring("wwwroot".Length)
                    .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                return Path.Combine(_env.WebRootPath, relative);
            }

            return Path.Combine(_env.ContentRootPath, relative);
        }

        [HttpPost("chunk/{sessionId}")]
        [RequestSizeLimit(15L * 1024 * 1024)] // 15 MB per chunk
        public async Task<IActionResult> UploadChunk(string sessionId, [FromQuery] int chunkIndex)
        {
            try
            {
                var session = await _context.TaskUploadSessions.FindAsync(sessionId);
                if (session == null) return NotFound("Session not found.");
                if (!TryGetCurrentUserId(out var userId) || !CanAccessSession(session, userId)) return NotFound();
                if (chunkIndex < 0 || chunkIndex >= session.TotalChunks) return BadRequest("Invalid chunk index.");

                if (session.Status != "Uploading")
                    return BadRequest($"Session is in '{session.Status}' state, cannot accept chunks.");

                if (Request.Form.Files.Count == 0)
                    return BadRequest("No chunk data received.");

                if (Request.Form.Files[0].Length <= 0 || Request.Form.Files[0].Length > 15L * 1024 * 1024)
                    return BadRequest("Invalid chunk size.");

                var tempPath = ToLocalNodePath(session.TempPath);
                Directory.CreateDirectory(tempPath);
                var chunkFile = Request.Form.Files[0];
                var chunkPath = Path.Combine(tempPath, $"chunk_{chunkIndex}");

                await using (var stream = new FileStream(chunkPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    await chunkFile.CopyToAsync(stream);
                }

                // Atomic increment to handle concurrent chunk uploads safely
                await _context.Database.ExecuteSqlRawAsync(
                    "UPDATE TaskUploadSessions SET ReceivedChunks = ReceivedChunks + 1, UpdatedAt = GETUTCDATE() WHERE Id = {0}",
                    sessionId);

                return Ok(new { success = true });
            }
            catch (Exception)
            {
                return StatusCode(500, "Upload chunk failed.");
            }
        }

        [HttpGet("status/{sessionId}")]
        public async Task<IActionResult> GetStatus(string sessionId)
        {
            TaskUploadSession? session;
            try
            {
                session = await _context.TaskUploadSessions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Id == sessionId);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { status = "Error", error = $"Status Error: {ex.GetType().Name}: {ex.Message}" });
            }

            if (session == null)
            {
                return Ok(new
                {
                    status = "Pending",
                    receivedChunks = 0,
                    totalChunks = 0,
                    error = "Upload session is not available yet. Please wait."
                });
            }

            if (!TryGetCurrentUserId(out var userId) || !CanAccessSession(session, userId))
                return NotFound();

            return Ok(new
            {
                status = session.Status,
                receivedChunks = session.ReceivedChunks,
                totalChunks = session.TotalChunks,
                error = session.ErrorMessage
            });
        }
        // Finalize upload endpoint
        [HttpPost("complete/{sessionId}")]
        public async Task<IActionResult> FinalizeUpload(string sessionId)
        {
            var session = await _context.TaskUploadSessions
                .FirstOrDefaultAsync(s => s.Id == sessionId);
            if (session == null) return NotFound("Session not found.");
            if (!TryGetCurrentUserId(out var userId) || !CanAccessSession(session, userId)) return NotFound();
            if (session.Status != "Uploading") return BadRequest($"Session is in '{session.Status}' state.");

            // Verify all chunks received
            if (session.ReceivedChunks < session.TotalChunks)
                return BadRequest("Not all chunks have been uploaded.");

            var finalDir = Path.Combine(_sharedUploadBasePath, "..", "Tasks", session.ProjectTaskId.ToString());
            finalDir = Path.GetFullPath(finalDir);
            Directory.CreateDirectory(finalDir);
            var finalFileName = $"{Guid.NewGuid():N}{Path.GetExtension(session.FileName)}";
            var finalPath = Path.Combine(finalDir, finalFileName);

            // Merge chunks
            using (var finalStream = new FileStream(finalPath, FileMode.Create))
            {
                for (int i = 0; i < session.TotalChunks; i++)
                {
                    var chunkPath = Path.Combine(ToLocalNodePath(session.TempPath), $"chunk_{i}");
                    if (!System.IO.File.Exists(chunkPath))
                        return StatusCode(500, $"Missing chunk {i}.");
                    using (var chunkStream = new FileStream(chunkPath, FileMode.Open, FileAccess.Read))
                    {
                        await chunkStream.CopyToAsync(finalStream);
                    }
                }
            }

            if (new FileInfo(finalPath).Length != session.TotalSize)
                return BadRequest("Uploaded file size does not match the declared size.");

            session.Status = "Completed";
            session.FinalPath = finalPath;
            session.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
            var attachment = await _context.Attachments.FirstOrDefaultAsync(a => a.UploadSessionId == session.Id);
            if (attachment != null)
            {
                attachment.Status = "Ready";
                attachment.FilePath = finalPath;
                attachment.FileSize = new FileInfo(finalPath).Length;
                attachment.UploadSessionId = null;
                attachment.UploadedAt = ServiceCore.Helpers.CairoTime.Now;
            }
            try { Directory.Delete(ToLocalNodePath(session.TempPath), true); } catch { }

            await _context.SaveChangesAsync();

            // Send notification to task members
            try
            {
                var task = await _context.ProjectTasks
                    .AsNoTracking()
                    .Include(t => t.Creator)
                    .Include(t => t.Assignee)
                    .Include(t => t.Assignees)
                    .Include(t => t.FollowUpMembers)
                    .Include(t => t.ExecutiveMembers)
                    .FirstOrDefaultAsync(t => t.Id == session.ProjectTaskId);

                if (task != null)
                {
                    var uploader = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == session.UserId);
                    var candidates = new List<User>();
                    if (task.Creator != null) candidates.Add(task.Creator);
                    if (task.Assignee != null) candidates.Add(task.Assignee);
                    if (task.Assignees != null) candidates.AddRange(task.Assignees);
                    if (task.FollowUpMembers != null) candidates.AddRange(task.FollowUpMembers);
                    if (task.ExecutiveMembers != null) candidates.AddRange(task.ExecutiveMembers);

                    var recipients = candidates
                        .Where(u => u != null && u.Id != session.UserId && !string.IsNullOrWhiteSpace(u.Email))
                        .GroupBy(u => u.Email.Trim().ToLowerInvariant())
                        .Select(g => g.First())
                        .ToList();

                    if (recipients.Any())
                    {
                        var uploaderName = uploader?.Name ?? "A user";
                        var taskTitle = System.Net.WebUtility.HtmlEncode(task.Title ?? $"Task #{task.Id}");
                        var fileName = System.Net.WebUtility.HtmlEncode(session.FileName);
                        var body = $@"
                            <div style='font-family: Arial, sans-serif; padding: 20px;'>
                                <h2>New File Uploaded to Task: #{task.Id}</h2>
                                <p><strong>Task:</strong> {taskTitle}</p>
                                <p><strong>Uploaded By:</strong> {System.Net.WebUtility.HtmlEncode(uploaderName)}</p>
                                <p><strong>File:</strong> {fileName}</p>
                                <br />
                                <p><a href='{Request.Scheme}://{Request.Host}/Tasks/Details/{task.Id}' style='padding: 10px 15px; background-color: #0d6efd; color: white; text-decoration: none; border-radius: 5px;'>View Task</a></p>
                            </div>";

                        foreach (var recipient in recipients)
                        {
                            await _emailService.SendEmailAsync(recipient.Email, "New File Uploaded to Task: " + (task.Title ?? task.Id.ToString()), body);
                        }
                    }
                }
            }
            catch
            {
                // Silently ignore notification failure so upload completion is not blocked
            }

            var relativeUrl = $"/uploads/{finalFileName}";
            return Ok(new { success = true, fileUrl = relativeUrl });
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
        }

        private bool CanAccessSession(TaskUploadSession session, int userId) =>
            User.IsInRole("Admin") || session.UserId == userId;

        private bool CanAccessTask(ProjectTask task, int userId) =>
            User.IsInRole("Admin")
            || task.CreatedById == userId
            || task.AssigneeId == userId
            || task.Project?.OwnerId == userId
            || task.Project?.TeamLeadId == userId;

        // List completed uploads for a task
        [HttpGet("completed/{taskId}")]
        public async Task<IActionResult> GetCompletedUploads(int taskId)
        {
            var attachments = await _context.Attachments
                .Where(a => a.ProjectTaskId == taskId && a.Status == "Ready")
                .Select(a => new { a.Id, a.FileName, a.FileSize, Url = $"/Tasks/DownloadAttachment/{a.Id}" })
                .ToListAsync();
            return Ok(attachments);
        }
    }
}
