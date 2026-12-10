using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Helpers;

namespace ServiceCore.Middlewares
{
    public class UserActivityMiddleware
    {
        private readonly RequestDelegate _next;

        public UserActivityMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            await _next(context);

            if (context.User?.Identity?.IsAuthenticated == true)
            {
                var userIdStr = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(userIdStr, out int userId) && userId > 0)
                {
                    try
                    {
                        var cache = context.RequestServices.GetService<IMemoryCache>();
                        string cacheKey = $"UserLastSeen_{userId}";

                        // Throttle DB updates to once every 2 minutes per user
                        if (cache == null || !cache.TryGetValue(cacheKey, out _))
                        {
                            cache?.Set(cacheKey, true, TimeSpan.FromMinutes(2));

                            // Run update in background scope so it never blocks or fails the HTTP request
                            var scopeFactory = context.RequestServices.GetService<IServiceScopeFactory>();
                            if (scopeFactory != null)
                            {
                                _ = Task.Run(async () =>
                                {
                                    try
                                    {
                                        using var scope = scopeFactory.CreateScope();
                                        var dbContext = scope.ServiceProvider.GetRequiredService<ServiceCoreDbContext>();
                                        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                                        
                                        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cts.Token);
                                        if (user != null)
                                        {
                                            user.LastSeenAt = CairoTime.Now;
                                            await dbContext.SaveChangesAsync(cts.Token);
                                        }
                                    }
                                    catch
                                    {
                                        // Ignore background tracking failures
                                    }
                                });
                            }
                        }
                    }
                    catch
                    {
                        // Ignore activity tracking errors
                    }
                }
            }
        }
    }
}
