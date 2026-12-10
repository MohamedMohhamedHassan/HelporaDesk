using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Models;
using ServiceCore.Data;
using ServiceCore.Services;
using ServiceCore.Constants;

namespace ServiceCore.Controllers
{
    // Viewing locations is available to Agents and Technical roles (for assigning to tickets/assets)
    // Creating / editing / deleting is Admin-only
    [Authorize]
    public class LocationsController : Controller
    {
        private readonly ServiceCoreDbContext _context;
        private readonly IPermissionService _permissionService;

        public LocationsController(ServiceCoreDbContext context, IPermissionService permissionService)
        {
            _context = context;
            _permissionService = permissionService;
        }

        // GET: Locations
        public async Task<IActionResult> Index()
        {
            if (!await _permissionService.HasPermissionAsync(User, Permissions.Locations_View))
                return Forbid();

            return View(await _context.Locations.ToListAsync());
        }

        // GET: Locations/Create
        public async Task<IActionResult> Create()
        {
            if (!await _permissionService.HasPermissionAsync(User, Permissions.Locations_Manage))
                return Forbid();

            return View();
        }

        // POST: Locations/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,Description")] Location location)
        {
            if (!await _permissionService.HasPermissionAsync(User, Permissions.Locations_Manage))
                return Forbid();

            if (ModelState.IsValid)
            {
                _context.Add(location);
                await _context.SaveChangesAsync();

                // Log activity
                var userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                int.TryParse(userIdStr, out int uId);

                _context.ActivityLogs.Add(new ActivityLog
                {
                    Action = "Created Location",
                    Description = $"New location '{location.Name}' was created.",
                    UserId = uId != 0 ? uId : null
                });
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }
            return View(location);
        }

        // GET: Locations/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (!await _permissionService.HasPermissionAsync(User, Permissions.Locations_Manage))
                return Forbid();

            if (id == null)
            {
                return NotFound();
            }

            var location = await _context.Locations.FindAsync(id);
            if (location == null)
            {
                return NotFound();
            }
            return View(location);
        }

        // POST: Locations/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description")] Location location)
        {
            if (!await _permissionService.HasPermissionAsync(User, Permissions.Locations_Manage))
                return Forbid();

            if (id != location.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(location);
                    await _context.SaveChangesAsync();

                    // Log activity
                    var userIdStrEdit = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    int.TryParse(userIdStrEdit, out int uIdEdit);

                    _context.ActivityLogs.Add(new ActivityLog
                    {
                        Action = "Updated Location",
                        Description = $"Location '{location.Name}' was updated.",
                        UserId = uIdEdit != 0 ? uIdEdit : null
                    });
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LocationExists(location.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(location);
        }

        // POST: Locations/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!await _permissionService.HasPermissionAsync(User, Permissions.Locations_Delete))
                return Forbid();

            var location = await _context.Locations.FindAsync(id);
            if (location != null)
            {
                var locName = location.Name;
                _context.Locations.Remove(location);
                await _context.SaveChangesAsync();

                // Log activity
                var userIdStrDelete = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                int.TryParse(userIdStrDelete, out int uIdDelete);

                _context.ActivityLogs.Add(new ActivityLog
                {
                    Action = "Deleted Location",
                    Description = $"Location '{locName}' was deleted.",
                    UserId = uIdDelete != 0 ? uIdDelete : null
                });
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private bool LocationExists(int id)
        {
            return _context.Locations.Any(e => e.Id == id);
        }
    }
}
