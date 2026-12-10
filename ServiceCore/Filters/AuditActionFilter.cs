using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using ServiceCore.Services;

namespace ServiceCore.Filters
{
    public class AuditActionFilter : IAsyncActionFilter
    {
        private static readonly HashSet<string> IgnoredActions = new(StringComparer.OrdinalIgnoreCase)
        {
            "Index",
            "Details",
            "Health"
        };

        private static readonly HashSet<string> IgnoredControllers = new(StringComparer.OrdinalIgnoreCase)
        {
            "AIChat",
            "Home",
            "Account",
            "Kanban"
        };

        private readonly IAuditLogService _auditLogService;

        public AuditActionFilter(IAuditLogService auditLogService)
        {
            _auditLogService = auditLogService;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var executed = await next();

            if (executed.Exception != null || context.HttpContext.User.Identity?.IsAuthenticated != true)
            {
                return;
            }

            if (context.ActionDescriptor is not ControllerActionDescriptor descriptor)
            {
                return;
            }

            var method = context.HttpContext.Request.Method;
            var actionName = descriptor.ActionName;
            var shouldLog = HttpMethods.IsPost(method)
                || HttpMethods.IsPut(method)
                || HttpMethods.IsPatch(method)
                || HttpMethods.IsDelete(method)
                || actionName.Contains("Download", StringComparison.OrdinalIgnoreCase)
                || actionName.Contains("Print", StringComparison.OrdinalIgnoreCase)
                || actionName.Contains("Export", StringComparison.OrdinalIgnoreCase);

            if (!shouldLog || IgnoredActions.Contains(actionName) || IgnoredControllers.Contains(descriptor.ControllerName))
            {
                return;
            }

            // If a controller already logged a manual ActivityLog for this request, skip
            if (context.HttpContext.Items.ContainsKey("ActivityLogAdded"))
            {
                return;
            }

            var entityId = context.ActionArguments.TryGetValue("id", out var idValue)
                ? idValue?.ToString()
                : context.ActionArguments.FirstOrDefault(a => a.Key.EndsWith("Id", StringComparison.OrdinalIgnoreCase)).Value?.ToString();

            await _auditLogService.LogAsync(
                context.HttpContext.User,
                context.HttpContext,
                $"{descriptor.ControllerName}.{actionName}",
                descriptor.ControllerName,
                entityId,
                null,
                new
                {
                    Method = method,
                    Path = context.HttpContext.Request.Path.ToString(),
                    Route = context.RouteData.Values.ToDictionary(k => k.Key, v => v.Value?.ToString())
                });
        }
    }
}
