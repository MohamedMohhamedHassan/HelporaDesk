using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly ServiceCoreDbContext _db;

        public NotificationsController(ServiceCoreDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string filter = "all")
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var query = _db.Notifications.AsNoTracking().Where(n => n.UserId == userId);

            query = filter?.ToLowerInvariant() switch
            {
                "read" => query.Where(n => n.IsRead),
                "unread" => query.Where(n => !n.IsRead),
                _ => query
            };

            ViewBag.Filter = filter?.ToLowerInvariant() ?? "all";

            var notifications = await query
                .OrderByDescending(n => n.CreatedAt)
                .Take(200)
                .ToListAsync();

            return View(notifications);
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(string filter = "all", int take = 50)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            if (userId == 0) return Json(new { count = 0, items = new object[] { } });

            var query = _db.Notifications.AsNoTracking().Where(n => n.UserId == userId);
            query = filter?.ToLowerInvariant() switch
            {
                "read" => query.Where(n => n.IsRead),
                "unread" => query.Where(n => !n.IsRead),
                _ => query
            };

            var items = await query
                .OrderByDescending(n => n.CreatedAt)
                .Take(Math.Clamp(take, 1, 200))
                .Select(n => new
                {
                    n.Id,
                    n.Title,
                    n.Message,
                    n.CreatedAt,
                    n.IsRead,
                    n.LinkAction
                })
                .ToListAsync();

            return Json(new { count = items.Count, items });
        }

        [HttpGet]
        public async Task<IActionResult> GetUnread()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            if (userId == 0) return Json(new { count = 0, items = new object[] { } });

            var activeLocId = HttpContext.GetActiveLocationId();
            var query = _db.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == userId && !n.IsRead);

            if (activeLocId.HasValue)
            {
                query = query.Where(n => n.LocationId == activeLocId.Value || n.LocationId == null);
            }

            var notifications = await query
                .OrderByDescending(n => n.CreatedAt)
                .Take(5)
                .ToListAsync();

            return Json(new { 
                count = notifications.Count,
                items = notifications.Select(n => new {
                    n.Id,
                    n.Title,
                    n.Message,
                    n.CreatedAt,
                    n.LinkAction
                })
            });
        }

        [HttpPost]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var notification = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);
            
            if (notification != null)
            {
                notification.IsRead = true;
                await _db.SaveChangesAsync();
            }

            return Ok();
        }

        [HttpPost]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var unread = await _db.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
            
            foreach (var n in unread)
            {
                n.IsRead = true;
            }

            await _db.SaveChangesAsync();
            return Ok();
        }
    }
}
