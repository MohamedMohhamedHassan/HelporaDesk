using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace ServiceCore.Services
{
    public class TaskFileStorage
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _env;

        public TaskFileStorage(IConfiguration configuration, IWebHostEnvironment env)
        {
            _configuration = configuration;
            _env = env;
        }

        public string SharedRoot => Normalize(_configuration["Storage:PhysicalSharedPath"])
            ?? Normalize(_configuration["Storage:SharedPath"])
            ?? Path.Combine(_env.ContentRootPath, "App_Data", "Shared");

        public string CanonicalSharedRoot => Normalize(_configuration["Storage:CanonicalSharedPath"])
            ?? Normalize(_configuration["Storage:SharedPath"])
            ?? SharedRoot;

        public string? FallbackRoot => Normalize(_configuration["Storage:FallbackUploadPath"]);

        public string? NodeSharePath => Normalize(_configuration["Storage:NodeSharePath"]);

        public string GetSharedTaskFolder(int taskId) => Path.Combine(SharedRoot, "Tasks", taskId.ToString());

        public string GetCanonicalTaskFilePath(int taskId, string fileName) =>
            Path.Combine(CanonicalSharedRoot, "Tasks", taskId.ToString(), fileName);

        public string GetPhysicalPathForCanonicalPath(string canonicalPath)
        {
            if (!string.IsNullOrWhiteSpace(CanonicalSharedRoot)
                && !string.IsNullOrWhiteSpace(SharedRoot)
                && canonicalPath.StartsWith(CanonicalSharedRoot, StringComparison.OrdinalIgnoreCase))
            {
                return SharedRoot + canonicalPath.Substring(CanonicalSharedRoot.Length);
            }

            return canonicalPath;
        }

        public IEnumerable<string> GetWritableTaskFolders(int taskId)
        {
            yield return GetSharedTaskFolder(taskId);

            if (!string.IsNullOrWhiteSpace(FallbackRoot))
            {
                yield return Path.Combine(FallbackRoot!, "Tasks", taskId.ToString());
            }

            yield return Path.Combine(_env.WebRootPath, "uploads", "tasks", taskId.ToString());
        }

        public bool IsSharedPath(string path) =>
            path.StartsWith(CanonicalSharedRoot, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(SharedRoot, StringComparison.OrdinalIgnoreCase);

        public bool IsFallbackPath(string path) =>
            !string.IsNullOrWhiteSpace(FallbackRoot)
            && path.StartsWith(FallbackRoot!, StringComparison.OrdinalIgnoreCase);

        public string ToStoredPath(string physicalPath, int taskId, string fileName)
        {
            if (physicalPath.StartsWith(SharedRoot, StringComparison.OrdinalIgnoreCase))
            {
                return GetCanonicalTaskFilePath(taskId, fileName);
            }

            return ToSharedNodePath(physicalPath);
        }

        public string ToSharedNodePath(string path)
        {
            if (string.IsNullOrWhiteSpace(NodeSharePath) || path.StartsWith(@"\\", StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }

            var webRoot = _env.WebRootPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!path.StartsWith(webRoot, StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }

            var relative = path.Substring(webRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return Path.Combine(NodeSharePath!, "wwwroot", relative);
        }

        private static string? Normalize(string? path) =>
            string.IsNullOrWhiteSpace(path)
                ? null
                : path.Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }
}
