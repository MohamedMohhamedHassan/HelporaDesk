using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Threading.Tasks;

namespace ServiceCore.Services
{
    public interface ISharedFileStorage
    {
        string SharedRoot { get; }
        string GetUploadFolder(string module);
        Task<(string relativePath, string physicalPath, long fileSize)> SaveFileAsync(IFormFile file, string module, string? subFolder = null);
        string? ResolvePhysicalPath(string? relativeOrPhysicalPath);
        bool DeleteFile(string? relativeOrPhysicalPath);
    }

    public class SharedFileStorage : ISharedFileStorage
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _env;

        public SharedFileStorage(IConfiguration configuration, IWebHostEnvironment env)
        {
            _configuration = configuration;
            _env = env;
        }

        public string SharedRoot
        {
            get
            {
                // Candidates in priority order:
                // 1. Configured Storage:PhysicalSharedPath or Storage:SharedPath
                // 2. Normal FS-SERVER hostname (works on PDC server in LAN): \\FS-SERVER\WData
                // 3. Normal FS-SERVER LAN IP: \\192.168.1.152\WData
                var configured = Normalize(_configuration["Storage:PhysicalSharedPath"])
                    ?? Normalize(_configuration["Storage:SharedPath"]);

                var candidates = new[]
                {
                    configured,
                    @"\\FS-SERVER\WData",
                    @"\\192.168.1.152\WData"
                };

                foreach (var path in candidates)
                {
                    if (string.IsNullOrWhiteSpace(path)) continue;
                    try
                    {
                        if (Directory.Exists(path))
                        {
                            return path;
                        }
                    }
                    catch
                    {
                        // Candidate unreachable from current network
                    }
                }

                return configured ?? @"\\FS-SERVER\WData";
            }
        }

        public string GetUploadFolder(string module)
        {
            var folder = Path.Combine(SharedRoot, "uploads", module.Trim('/', '\\'));
            try
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }
            catch
            {
                // Fallback to local wwwroot if shared storage is temporarily unreachable
                var localFolder = Path.Combine(_env.WebRootPath, "uploads", module.Trim('/', '\\'));
                if (!Directory.Exists(localFolder))
                {
                    Directory.CreateDirectory(localFolder);
                }
                return localFolder;
            }

            return folder;
        }

        public async Task<(string relativePath, string physicalPath, long fileSize)> SaveFileAsync(IFormFile file, string module, string? subFolder = null)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("File cannot be empty.", nameof(file));

            var ext = Path.GetExtension(file.FileName);
            var uniqueFileName = $"{Guid.NewGuid()}{ext}";

            var baseFolder = GetUploadFolder(module);
            if (!string.IsNullOrWhiteSpace(subFolder))
            {
                baseFolder = Path.Combine(baseFolder, subFolder.Trim('/', '\\'));
                if (!Directory.Exists(baseFolder))
                {
                    Directory.CreateDirectory(baseFolder);
                }
            }

            var physicalPath = Path.Combine(baseFolder, uniqueFileName);

            using (var stream = new FileStream(physicalPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await file.CopyToAsync(stream);
            }

            // Also replicate to local wwwroot so static file serving / direct links continue working seamlessly
            try
            {
                var localFolder = Path.Combine(_env.WebRootPath, "uploads", module.Trim('/', '\\'));
                if (!string.IsNullOrWhiteSpace(subFolder))
                {
                    localFolder = Path.Combine(localFolder, subFolder.Trim('/', '\\'));
                }
                if (!Directory.Exists(localFolder))
                {
                    Directory.CreateDirectory(localFolder);
                }
                var localPath = Path.Combine(localFolder, uniqueFileName);
                if (!string.Equals(physicalPath, localPath, StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(physicalPath, localPath, overwrite: true);
                }
            }
            catch
            {
                // Best effort local mirror
            }

            var relativePath = $"/uploads/{module.Trim('/', '\\')}/{(string.IsNullOrWhiteSpace(subFolder) ? "" : subFolder.Trim('/', '\\') + "/")}{uniqueFileName}";

            return (relativePath, physicalPath, file.Length);
        }

        public string? ResolvePhysicalPath(string? relativeOrPhysicalPath)
        {
            if (string.IsNullOrWhiteSpace(relativeOrPhysicalPath))
                return null;

            // 1. If it's already an existing physical path (UNC or local)
            if (File.Exists(relativeOrPhysicalPath))
                return relativeOrPhysicalPath;

            var clean = relativeOrPhysicalPath.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);

            // 2. Search all candidate shared roots
            var candidateRoots = new[]
            {
                SharedRoot,
                @"\\FS-SERVER\WData",
                @"\\192.168.1.152\WData"
            };

            foreach (var root in candidateRoots)
            {
                try
                {
                    var p1 = Path.Combine(root, clean);
                    if (File.Exists(p1)) return p1;

                    if (!clean.StartsWith("uploads", StringComparison.OrdinalIgnoreCase))
                    {
                        var p2 = Path.Combine(root, "uploads", clean);
                        if (File.Exists(p2)) return p2;
                    }
                }
                catch { }
            }

            // 3. Check local wwwroot
            var localCandidate = Path.Combine(_env.WebRootPath, clean);
            if (File.Exists(localCandidate))
                return localCandidate;

            // 4. Try PDC / SDC local node shares if available
            try
            {
                var pdcCandidate = Path.Combine(@"\\26.26.152.112\HelporaDesk\wwwroot", clean);
                if (File.Exists(pdcCandidate))
                    return pdcCandidate;

                var sdcCandidate = Path.Combine(@"\\26.63.56.214\HelporaDesk\wwwroot", clean);
                if (File.Exists(sdcCandidate))
                    return sdcCandidate;
            }
            catch { }

            return null;
        }

        public bool DeleteFile(string? relativeOrPhysicalPath)
        {
            if (string.IsNullOrWhiteSpace(relativeOrPhysicalPath))
                return false;

            bool deleted = false;

            if (Path.IsPathRooted(relativeOrPhysicalPath) && File.Exists(relativeOrPhysicalPath))
            {
                try { File.Delete(relativeOrPhysicalPath); deleted = true; } catch { }
            }

            var clean = relativeOrPhysicalPath.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);

            var candidateRoots = new[]
            {
                SharedRoot,
                @"\\FS-SERVER\WData",
                @"\\192.168.1.152\WData"
            };

            foreach (var root in candidateRoots)
            {
                try
                {
                    var p1 = Path.Combine(root, clean);
                    if (File.Exists(p1)) { File.Delete(p1); deleted = true; }

                    if (!clean.StartsWith("uploads", StringComparison.OrdinalIgnoreCase))
                    {
                        var p2 = Path.Combine(root, "uploads", clean);
                        if (File.Exists(p2)) { File.Delete(p2); deleted = true; }
                    }
                }
                catch { }
            }

            // Delete from local wwwroot
            try
            {
                var localPath = Path.Combine(_env.WebRootPath, clean);
                if (File.Exists(localPath)) { File.Delete(localPath); deleted = true; }
            }
            catch { }

            // Delete from PDC node
            try
            {
                var pdcPath = Path.Combine(@"\\26.26.152.112\HelporaDesk\wwwroot", clean);
                if (File.Exists(pdcPath)) { File.Delete(pdcPath); deleted = true; }
            }
            catch { }

            // Delete from SDC node
            try
            {
                var sdcPath = Path.Combine(@"\\26.63.56.214\HelporaDesk\wwwroot", clean);
                if (File.Exists(sdcPath)) { File.Delete(sdcPath); deleted = true; }
            }
            catch { }

            return deleted;
        }

        private static string? Normalize(string? path) =>
            string.IsNullOrWhiteSpace(path)
                ? null
                : path.Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }
}
