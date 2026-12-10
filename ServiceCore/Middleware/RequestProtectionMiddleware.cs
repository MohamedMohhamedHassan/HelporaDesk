using System.Net;

namespace ServiceCore.Middleware
{
    public class RequestProtectionMiddleware
    {
        private static readonly string[] BlockedPathFragments =
        {
            "../",
            "..\\",
            "%2e%2e",
            "%252e%252e",
            "/bin/",
            "/obj/",
            "/appsettings",
            "/web.config",
            "/.git",
            "/.env"
        };

        private static readonly string[] SqlProbeFragments =
        {
            " union select ",
            "' or '1'='1",
            "\" or \"1\"=\"1",
            ";--",
            "/*",
            "*/",
            " xp_",
            "information_schema",
            " waitfor delay "
        };

        private readonly RequestDelegate _next;
        private readonly ILogger<RequestProtectionMiddleware> _logger;

        public RequestProtectionMiddleware(RequestDelegate next, ILogger<RequestProtectionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var target = $"{context.Request.Path}{context.Request.QueryString}";
            var decoded = WebUtility.UrlDecode(target).ToLowerInvariant();

            if (context.Request.QueryString.Value?.Length > 4096)
            {
                await BlockAsync(context, "Oversized query string");
                return;
            }

            if (BlockedPathFragments.Any(decoded.Contains) || SqlProbeFragments.Any(decoded.Contains))
            {
                _logger.LogWarning(
                    "Blocked suspicious request {Method} {Path} from {RemoteIp}",
                    context.Request.Method,
                    target,
                    context.Connection.RemoteIpAddress);

                await BlockAsync(context, "Suspicious request");
                return;
            }

            await _next(context);
        }

        private static async Task BlockAsync(HttpContext context, string message)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsync(message);
        }
    }
}
