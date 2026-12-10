using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class ActivitiesController : Controller
    {
        private readonly ServiceCoreDbContext _db;

        public ActivitiesController(ServiceCoreDbContext db)
        {
            _db = db;
        }

        private bool HasPermission(string feature)
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role == "Admin") return true;
            return _db.RolePermissions.Any(p => p.RoleName == role && p.FeatureKey == feature && p.IsAllowed);
        }

        public async Task<IActionResult> Index(string search = "", int page = 1)
        {
            if (!HasPermission(ServiceCore.Constants.Permissions.Activities_View)) return Forbid();
            
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var role = User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;

            var currentUser = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var query = _db.ActivityLogs
                .Include(a => a.User)
                .Include(a => a.Project)
                .Include(a => a.Ticket)
                .Include(a => a.Asset)
                .Include(a => a.Location)
                .AsQueryable();

            // Apply Location Filter
            if (userLocationId.HasValue)
            {
                query = query.Where(a => a.LocationId == userLocationId.Value || a.LocationId == null);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(a => a.Action.Contains(search) || a.Description.Contains(search) || a.User.Name.Contains(search));
            }

            int pageSize = 20;
            var totalCount = await query.CountAsync();
            var logs = await query
                .OrderByDescending(a => a.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)System.Math.Ceiling(totalCount / (double)pageSize);

            return View(logs);
        }
    }
}
