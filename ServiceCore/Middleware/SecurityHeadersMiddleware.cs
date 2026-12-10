using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace ServiceCore.Middleware
{
    /// <summary>
    /// Adds common security response headers to mitigate a range of attacks and improve Chrome safety warnings.
    /// </summary>
    public class SecurityHeadersMiddleware
    {
        private readonly RequestDelegate _next;

        public SecurityHeadersMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Prevent MIME type sniffing
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            // Prevent click‑jacking
            context.Response.Headers["X-Frame-Options"] = "DENY";
            // Basic XSS protection (modern browsers ignore but harmless)
            context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
            // Referrer policy
            context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            // Content Security Policy – adjust as needed for your resources
            context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; script-src 'self' 'unsafe-inline' https://cdnjs.cloudflare.com; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; font-src 'self' https://fonts.gstatic.com; img-src 'self' data:; connect-src 'self';";

            await _next(context);
        }
    }
}
