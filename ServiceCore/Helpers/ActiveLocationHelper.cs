using Microsoft.AspNetCore.Http;
using System;
using System.Security.Claims;

namespace ServiceCore.Helpers
{
    public static class ActiveLocationHelper
    {
        public const string CookieName = "ActiveLocationId";

        // Roles that are allowed to override their active location
        public static readonly string[] AllowedLocationSwitchRoles =
            new[] { "Admin", "Administrator", "Manager", "Agent", "Technical", "Team Leader", "Marketing Specialist", "Creative Art Director" };

        /// <summary>
        /// Checks whether the user's role is allowed to switch or override active location.
        /// </summary>
        public static bool CanSwitchLocation(this HttpContext context)
        {
            var role = context.User?.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            return Array.Exists(AllowedLocationSwitchRoles,
                r => r.Equals(role, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Resolves the effective location ID for filtering or assignment.
        /// If the user is privileged and has set an active location override (via cookie/session), that value is returned.
        /// If override is -1 ("All locations"), null is returned.
        /// If user is not privileged or has no override set, the user's default LocationId is returned.
        /// </summary>
        public static int? ResolveEffectiveLocationId(this HttpContext context, int? userDefaultLocationId)
        {
            if (context.CanSwitchLocation())
            {
                // Check if an override is present
                if (context.TryGetRawActiveLocationId(out int rawLocId))
                {
                    return rawLocId == -1 ? (int?)null : rawLocId;
                }
            }

            return userDefaultLocationId;
        }

        /// <summary>
        /// Returns true if an active location override is set in cookie or session.
        /// rawLocationId contains the value (which may be -1 for "All").
        /// </summary>
        public static bool TryGetRawActiveLocationId(this HttpContext context, out int rawLocationId)
        {
            rawLocationId = 0;

            // 1. Try reading from HttpOnly cookie first
            if (context.Request.Cookies.TryGetValue(CookieName, out var cookieVal)
                && int.TryParse(cookieVal, out int cookieLocId))
            {
                rawLocationId = cookieLocId;
                return true;
            }

            // 2. Fallback to Session
            try
            {
                var sessionLocId = context.Session.GetInt32(CookieName);
                if (sessionLocId.HasValue)
                {
                    rawLocationId = sessionLocId.Value;
                    return true;
                }
            }
            catch
            {
                // Ignore session access exceptions
            }

            return false;
        }

        /// <summary>
        /// Returns the active location ID for the current request.
        /// For privileged roles (Admin/Agent/Technical/Team Leader) this may be a session/cookie override.
        /// For all other roles the session/cookie value is IGNORED and null is returned.
        /// </summary>
        public static int? GetActiveLocationId(this HttpContext context)
        {
            // Only privileged roles may use the session/cookie location override
            if (!context.CanSwitchLocation())
                return null;

            if (context.TryGetRawActiveLocationId(out int rawLocId))
            {
                return rawLocId == -1 ? (int?)null : rawLocId;
            }

            return null;
        }

        /// <summary>
        /// Writes the active location to both the HttpOnly cookie and the session.
        /// Should only be called from SetLocation after role validation.
        /// </summary>
        public static void SetActiveLocationId(this HttpContext context, int locationId)
        {
            try
            {
                context.Response.Cookies.Append(CookieName, locationId.ToString(), new CookieOptions
                {
                    HttpOnly = true,
                    Secure = context.Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(1)
                });
            }
            catch { }

            try
            {
                context.Session.SetInt32(CookieName, locationId);
            }
            catch { }
        }
    }
}
