using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;
using ServiceCore.Services;

namespace ServiceCore.Workers
{
    public class FallbackUploadSyncWorker : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<FallbackUploadSyncWorker> _logger;
        private readonly TaskFileStorage _storage;

        public FallbackUploadSyncWorker(IServiceProvider services, ILogger<FallbackUploadSyncWorker> logger, TaskFileStorage storage)
        {
            _services = services;
            _logger = logger;
            _storage = storage;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SyncFallbackUploadsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while syncing fallback task uploads to shared storage.");
                }

                await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
            }
        }

        private async Task SyncFallbackUploadsAsync(CancellationToken cancellationToken)
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ServiceCoreDbContext>();

            var attachments = await db.Attachments
                .Where(a => a.FilePath != null && a.FilePath != "" && a.Status == "Ready")
                .OrderByDescending(a => a.UploadedAt)
                .Take(500)
                .ToListAsync(cancellationToken);

            foreach (var attachment in attachments.Where(a => IsSyncCandidate(a.FilePath)))
            {
                var newPath = TrySyncPath(attachment.FilePath!, attachment.ProjectTaskId, attachment.FileName);
                if (string.IsNullOrWhiteSpace(newPath)) continue;

                attachment.FilePath = newPath;
            }

            var comments = await db.Comments
                .Where(c => c.AttachmentPath != null && c.AttachmentPath != "")
                .OrderByDescending(c => c.CreatedAt)
                .Take(500)
                .ToListAsync(cancellationToken);

            foreach (var comment in comments.Where(c => IsSyncCandidate(c.AttachmentPath)))
            {
                var newPath = TrySyncPath(comment.AttachmentPath!, comment.ProjectTaskId, comment.AttachmentFileName);
                if (string.IsNullOrWhiteSpace(newPath)) continue;

                comment.AttachmentPath = newPath;
                comment.AttachmentFileName ??= Path.GetFileName(newPath);
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        private bool IsSyncCandidate(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            if (_storage.IsSharedPath(path)) return false;
            return path.StartsWith(@"\\", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/", StringComparison.OrdinalIgnoreCase)
                || Path.IsPathRooted(path);
        }

        private string? TrySyncPath(string storedPath, int taskId, string? preferredName)
        {
            try
            {
                var sourcePath = ResolveExistingSource(storedPath);
                if (string.IsNullOrWhiteSpace(sourcePath)) return null;

                var fileName = Path.GetFileName(sourcePath);
                if (string.IsNullOrWhiteSpace(fileName)) return null;

                var sharedFolder = _storage.GetSharedTaskFolder(taskId);
                Directory.CreateDirectory(sharedFolder);

                var targetPath = Path.Combine(sharedFolder, fileName);
                if (!File.Exists(targetPath))
                {
                    File.Copy(sourcePath, targetPath, overwrite: false);
                }

                return _storage.GetCanonicalTaskFilePath(taskId, fileName);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
            {
                _logger.LogWarning(ex, "Could not sync fallback upload {StoredPath} to shared storage.", storedPath);
                return null;
            }
        }

        private string? ResolveExistingSource(string storedPath)
        {
            var candidates = new[]
            {
                storedPath,
                _storage.GetPhysicalPathForCanonicalPath(storedPath)
            };

            return candidates
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(File.Exists);
        }
    }
}
