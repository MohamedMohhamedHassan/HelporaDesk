using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ServiceCore.Data;

namespace ServiceCore.Workers
{
    public class ChunkMergeWorker : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<ChunkMergeWorker> _logger;
        private readonly IWebHostEnvironment _env;
        private readonly string? _nodeSharePath;

        public ChunkMergeWorker(IServiceProvider services, ILogger<ChunkMergeWorker> logger, IWebHostEnvironment env, IConfiguration config)
        {
            _services = services;
            _logger = logger;
            _env = env;
            _nodeSharePath = config.GetValue<string>("Storage:NodeSharePath");
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessReadySessionsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in ChunkMergeWorker");
                }
                
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        private async Task ProcessReadySessionsAsync(CancellationToken stoppingToken)
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ServiceCoreDbContext>();

            // Find sessions that have received all chunks. A session can be visible
            // to both web nodes, but local temp files only exist on the node that
            // received the chunks, so a node must skip sessions whose temp path is
            // not visible from that machine.
            var readySessions = await db.TaskUploadSessions
                .Where(s => s.ReceivedChunks == s.TotalChunks
                    && (s.Status == "Uploading"
                        || (s.Status == "Error" && s.ErrorMessage != null && s.ErrorMessage.StartsWith("Merge failed: Temp path not found"))))
                .ToListAsync(stoppingToken);

            foreach (var session in readySessions)
            {
                var tempPath = ToLocalNodePath(session.TempPath);
                if (string.IsNullOrEmpty(tempPath) || !Directory.Exists(tempPath))
                {
                    continue;
                }

                session.Status = "Merging";
                session.ErrorMessage = null;
                session.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
                await db.SaveChangesAsync(stoppingToken);

                try
                {
                    MergeChunks(session, tempPath);
                    session.Status = "Moving"; // Ready for transfer worker
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Failed to merge session {session.Id}");
                    session.Status = "Error";
                    session.ErrorMessage = $"Merge failed: {ex.Message}";
                }

                session.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
                await db.SaveChangesAsync(stoppingToken);
            }
        }

        private void MergeChunks(Models.TaskUploadSession session, string tempPath)
        {
            if (string.IsNullOrEmpty(tempPath) || !Directory.Exists(tempPath))
                throw new DirectoryNotFoundException($"Temp path not found: {session.TempPath}");

            var mergedFilePath = Path.Combine(tempPath, session.FileName);
            
            // Delete if exists (shouldn't happen)
            if (File.Exists(mergedFilePath)) File.Delete(mergedFilePath);

            using (var fs = new FileStream(mergedFilePath, FileMode.Create, FileAccess.Write))
            {
                for (int i = 0; i < session.TotalChunks; i++)
                {
                    var chunkPath = Path.Combine(tempPath, $"chunk_{i}");
                    if (!File.Exists(chunkPath))
                        throw new FileNotFoundException($"Missing chunk: {chunkPath}");

                    using (var chunkStream = new FileStream(chunkPath, FileMode.Open, FileAccess.Read))
                    {
                        chunkStream.CopyTo(fs);
                    }
                }
            }

            // Verify size
            var fi = new FileInfo(mergedFilePath);
            if (fi.Length != session.TotalSize)
            {
                throw new Exception($"Merged size {fi.Length} does not match expected {session.TotalSize}");
            }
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
