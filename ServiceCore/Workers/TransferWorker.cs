using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using ServiceCore.Data;
using ServiceCore.Models;
using ServiceCore.Services;

namespace ServiceCore.Workers
{
    public class TransferWorker : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<TransferWorker> _logger;
        private readonly IWebHostEnvironment _env;
        private readonly ServiceCore.Services.TaskFileStorage _taskFileStorage;
        private readonly string? _nodeSharePath;

        public TransferWorker(IServiceProvider services, ILogger<TransferWorker> logger, IConfiguration config, IWebHostEnvironment env, ServiceCore.Services.TaskFileStorage taskFileStorage)
        {
            _services = services;
            _logger = logger;
            _env = env;
            _taskFileStorage = taskFileStorage;
            _nodeSharePath = config.GetValue<string>("Storage:NodeSharePath");
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessTransferSessionsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in TransferWorker");
                }
                
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }

        private async Task ProcessTransferSessionsAsync(CancellationToken stoppingToken)
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ServiceCoreDbContext>();

            var transferSessions = await db.TaskUploadSessions
                .Where(s => s.Status == "Moving")
                .ToListAsync(stoppingToken);

            foreach (var session in transferSessions)
            {
                var tempPath = ToLocalNodePath(session.TempPath);
                if (string.IsNullOrEmpty(tempPath) || !Directory.Exists(tempPath))
                {
                    continue;
                }

                try
                {
                    await TransferAndVerifyAsync(session, db, tempPath, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Failed to transfer session {session.Id}");
                    session.RetryCount++;
                    
                    if (session.RetryCount > 3)
                    {
                        session.Status = "Error";
                        session.ErrorMessage = $"Transfer failed after 3 retries: {ex.Message}";
                    }
                    
                    session.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
                    await db.SaveChangesAsync(stoppingToken);
                }
            }
        }

        private async Task TransferAndVerifyAsync(Models.TaskUploadSession session, ServiceCoreDbContext db, string tempPath, CancellationToken stoppingToken)
        {
            var sourceFile = Path.Combine(tempPath, session.FileName);
            if (!File.Exists(sourceFile))
                throw new FileNotFoundException($"Source file not found: {sourceFile}");

            // 1. Compute Source Hash
            session.Sha256Source = ComputeSha256(sourceFile);
            
            // 2. Prepare Destination. Prefer HA shared storage, then fall back to
            // the local node so uploads keep working if SMB permissions are broken.
            var targetDir = GetWritableTargetDirectory(session.ProjectTaskId);
            
            // Ensure unique filename
            var safeName = Guid.NewGuid().ToString("N") + Path.GetExtension(session.FileName);
            var finalPath = Path.Combine(targetDir, safeName);
            
            // 3. Copy File
            File.Copy(sourceFile, finalPath, overwrite: true);
            
            // 4. Compute Destination Hash
            session.Sha256Destination = ComputeSha256(finalPath);
            
            // 5. Verify
            if (session.Sha256Source != session.Sha256Destination)
            {
                File.Delete(finalPath);
                throw new Exception("SHA-256 verification failed. Hashes do not match.");
            }
            
            // 6. Success - Update session & attachment
            session.FinalPath = _taskFileStorage.ToStoredPath(finalPath, session.ProjectTaskId, safeName);
            session.Status = "Ready";
            session.ErrorMessage = null;
            session.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;

            var attachment = await db.Attachments.FirstOrDefaultAsync(a => a.UploadSessionId == session.Id);
            if (attachment != null)
            {
                attachment.FilePath = session.FinalPath;
                attachment.Status = "Ready";
                attachment.UploadSessionId = null; // Unlink
            }

            await db.SaveChangesAsync(stoppingToken);

            if (attachment != null)
            {
                await SendUploadNotificationAsync(session, attachment, db, stoppingToken);
            }

            // 7. Cleanup Temp Folder
            try
            {
                if (Directory.Exists(tempPath))
                {
                    Directory.Delete(tempPath, true);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"Failed to clean up temp folder {session.TempPath}");
            }
        }

        private string ComputeSha256(string filePath)
        {
            using var sha256 = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            var hash = sha256.ComputeHash(stream);
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }

        private string GetWritableTargetDirectory(int taskId)
        {
            var taskIdText = taskId.ToString();
            var candidates = _taskFileStorage.GetWritableTaskFolders(taskId);

            foreach (var targetDir in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    Directory.CreateDirectory(targetDir);
                    var probe = Path.Combine(targetDir, ".write-test");
                    File.WriteAllText(probe, "ok");
                    File.Delete(probe);

                    if (!_taskFileStorage.IsSharedPath(targetDir))
                    {
                        _logger.LogWarning("Shared upload storage is not writable. Using local upload fallback path {TargetDir}", targetDir);
                    }

                    return targetDir;
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
                {
                    _logger.LogWarning(ex, "Upload target directory is not writable: {TargetDir}", targetDir);
                }
            }

            throw new UnauthorizedAccessException($"No writable upload target is available for task {taskId}.");
        }

        private async Task SendUploadNotificationAsync(Models.TaskUploadSession session, Models.Attachment attachment, ServiceCoreDbContext db, CancellationToken stoppingToken)
        {
            var task = await db.ProjectTasks
                .AsNoTracking()
                .Include(t => t.Creator)
                .Include(t => t.Assignee)
                .Include(t => t.Assignees)
                .Include(t => t.FollowUpMembers)
                .Include(t => t.ExecutiveMembers)
                .Include(t => t.Project).ThenInclude(p => p.TeamMembers)
                .Include(t => t.Project).ThenInclude(p => p.FollowUpMembers)
                .Include(t => t.Project).ThenInclude(p => p.ExecutiveMembers)
                .FirstOrDefaultAsync(t => t.Id == session.ProjectTaskId, stoppingToken);

            if (task == null)
            {
                return;
            }

            var uploader = await db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == session.UserId, stoppingToken);

            var recipients = GetTaskUploadNotificationRecipients(task)
                .Where(u => u.Id != session.UserId)
                .ToList();

            if (!recipients.Any())
            {
                return;
            }

            var emailService = _services.GetRequiredService<IEmailService>();
            var uploaderName = uploader?.Name ?? "A user";
            var taskTitle = WebUtility.HtmlEncode(task.Title ?? $"Task #{task.Id}");
            var fileName = WebUtility.HtmlEncode(attachment.FileName);
            var body = $@"
                <div style='font-family: Arial, sans-serif; padding: 20px;'>
                    <h2>New File Uploaded to Task: #{task.Id}</h2>
                    <p><strong>Task:</strong> {taskTitle}</p>
                    <p><strong>Uploaded By:</strong> {WebUtility.HtmlEncode(uploaderName)}</p>
                    <p><strong>File:</strong> {fileName}</p>
                </div>";

            foreach (var recipient in recipients)
            {
                if (stoppingToken.IsCancellationRequested)
                {
                    break;
                }

                try
                {
                    await emailService.SendEmailAsync(recipient.Email, "New File Uploaded to Task: " + (task.Title ?? task.Id.ToString()), body);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send task upload notification for task {TaskId} to {Email}", task.Id, recipient.Email);
                }
            }
        }

        private static List<User> GetTaskUploadNotificationRecipients(ProjectTask task)
        {
            var candidates = new List<User>();

            if (task.Creator != null) candidates.Add(task.Creator);
            if (task.Assignee != null) candidates.Add(task.Assignee);
            if (task.Assignees != null) candidates.AddRange(task.Assignees);
            if (task.FollowUpMembers != null) candidates.AddRange(task.FollowUpMembers);
            if (task.ExecutiveMembers != null) candidates.AddRange(task.ExecutiveMembers);

            return candidates
                .Where(u => u != null && !string.IsNullOrWhiteSpace(u.Email))
                .GroupBy(u => u.Email.Trim().ToLowerInvariant())
                .Select(g => g.First())
                .ToList();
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
    }
}
