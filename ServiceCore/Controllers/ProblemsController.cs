using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using ServiceCore.Data;
using ServiceCore.Models;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class ProblemsController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly ServiceCore.Services.IAccessScopeService _accessScopeService;

        public ProblemsController(ServiceCoreDbContext db, ServiceCore.Services.IAccessScopeService accessScopeService)
        {
            _db = db;
            _accessScopeService = accessScopeService;
        }

        public async Task<IActionResult> Index(string search = "", string status = "", string priority = "")
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;

            var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var query = _db.Problems
                .Include(p => p.Category)
                .Include(p => p.AssignedTo)
                .Include(p => p.LinkedIncidents)
                .AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var scopeLocations = await _accessScopeService.GetAllowedLocationIdsAsync(User, "Problems");
                query = scopeLocations.Count == 0 ? query.Where(_ => false) : query.Where(p => p.LocationId.HasValue && scopeLocations.Contains(p.LocationId.Value));
            }

            // Apply Location Filter
            if (userLocationId.HasValue)
            {
                query = query.Where(p => p.LocationId == userLocationId.Value);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.Title.Contains(search) || p.Description.Contains(search));
            }

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(p => p.Status == status);
            }

            if (!string.IsNullOrEmpty(priority))
            {
                query = query.Where(p => p.Priority == priority);
            }

            var problems = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
            
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.Priority = priority;

            return View(problems);
        }

        public async Task<IActionResult> Details(int id)
        {
            var problem = await _db.Problems
                .Include(p => p.Category)
                .Include(p => p.AssignedTo)
                .Include(p => p.Creator)
                .Include(p => p.LinkedIncidents)
                    .ThenInclude(pi => pi.Ticket)
                        .ThenInclude(t => t.Status)
                .Include(p => p.Activities)
                    .ThenInclude(a => a.User)
                .Include(p => p.Asset)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (problem == null) return NotFound();

            return View(problem);
        }

        public IActionResult Create(string? title = null, string? description = null, int? categoryId = null)
        {
            ViewBag.Categories = _db.TicketCategories.ToList();
            ViewBag.Users = _db.Users.ToList();

            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(userIdString, out int userId))
            {
                ViewBag.UserAssets = _db.Assets.Where(a => a.UserId == userId).ToList();
            }
            else
            {
                ViewBag.UserAssets = new List<Asset>();
            }
            
            var model = new Problem
            {
                Title = title ?? "",
                Description = description ?? "",
                CategoryId = categoryId
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Problem problem)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            problem.CreatedById = userId;
            problem.CreatedAt = ServiceCore.Helpers.CairoTime.Now;
            problem.Status = "Open";

            ModelState.Remove(nameof(problem.Asset));
            ModelState.Remove(nameof(problem.Creator));

            if (ModelState.IsValid)
            {
                // Auto-set LocationId if not provided
                if (problem.LocationId == null || problem.LocationId == 0)
                {
                    var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
                    problem.LocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);
                }

                _db.Add(problem);
                await _db.SaveChangesAsync();

                await LogActivity(problem.Id, "Created", "Problem record was created.");
                // Log activity
                _db.ActivityLogs.Add(new ActivityLog
                {
                    Action = "Created Problem",
                    Description = $"Problem #{problem.Id} '{problem.Title}' was created.",
                    UserId = userId,
                    LocationId = problem.LocationId
                });
                await _db.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            ViewBag.Categories = _db.TicketCategories.ToList();
            ViewBag.Users = _db.Users.ToList();
            
            var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(uidStr, out int uid))
            {
                ViewBag.UserAssets = _db.Assets.Where(a => a.UserId == uid).ToList();
            }
            else
            {
                ViewBag.UserAssets = new List<Asset>();
            }

            return View(problem);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var problem = await _db.Problems.FindAsync(id);
            if (problem == null) return NotFound();

            ViewBag.Categories = _db.TicketCategories.ToList();
            ViewBag.Users = _db.Users.ToList();

            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(userIdString, out int userId))
            {
                ViewBag.UserAssets = _db.Assets.Where(a => a.UserId == userId).ToList();
            }
            else
            {
                ViewBag.UserAssets = new List<Asset>();
            }

            return View(problem);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Problem problem)
        {
            if (id != problem.Id) return NotFound();

            ModelState.Remove(nameof(problem.Asset));
            ModelState.Remove(nameof(problem.Creator));

            if (ModelState.IsValid)
            {
                try
                {
                    var existing = await _db.Problems.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
                    problem.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
                    
                    if (problem.Status == "Closed" && existing?.Status != "Closed")
                    {
                        problem.ClosedAt = ServiceCore.Helpers.CairoTime.Now;
                    }

                    _db.Update(problem);
                    await _db.SaveChangesAsync();
                    
                    await LogActivity(problem.Id, "Updated", "Problem details were updated.");
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProblemExists(problem.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Details), new { id = problem.Id });
            }

            ViewBag.Categories = _db.TicketCategories.ToList();
            ViewBag.Users = _db.Users.ToList();
            
            var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(uidStr, out int uid))
            {
                ViewBag.UserAssets = _db.Assets.Where(a => a.UserId == uid).ToList();
            }
            else
            {
                ViewBag.UserAssets = new List<Asset>();
            }

            return View(problem);
        }

        [HttpPost]
        public async Task<IActionResult> LinkIncident(int problemId, int ticketId)
        {
            var exists = await _db.ProblemIncidents.AnyAsync(pi => pi.ProblemId == problemId && pi.TicketId == ticketId);
            if (!exists)
            {
                var link = new ProblemIncident
                {
                    ProblemId = problemId,
                    TicketId = ticketId,
                    LinkedAt = ServiceCore.Helpers.CairoTime.Now
                };
                _db.ProblemIncidents.Add(link);
                await _db.SaveChangesAsync();

                await LogActivity(problemId, "Incident Linked", $"Incident #{ticketId} was linked to this problem.");
            }
            return RedirectToAction(nameof(Details), new { id = problemId });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateRCA(int id, string rootCause, string workaround, string permanentFix, string rcaMethod, string investigationNotes, string status)
        {
            var problem = await _db.Problems.FindAsync(id);
            if (problem == null) return NotFound();

            problem.RootCause = rootCause;
            problem.Workaround = workaround;
            problem.PermanentFix = permanentFix;
            problem.RCAMethod = rcaMethod;
            problem.InvestigationNotes = investigationNotes;
            problem.Status = status;
            problem.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;

            if (status == "Closed") problem.ClosedAt = ServiceCore.Helpers.CairoTime.Now;

            _db.Update(problem);
            await _db.SaveChangesAsync();

            await LogActivity(id, "RCA Updated", "Root Cause Analysis and status were updated.");

            return RedirectToAction(nameof(Details), new { id = id });
        }

        [HttpGet]
        public async Task<IActionResult> GetLinkableIncidents(string term)
        {
            var tickets = await _db.Tickets
                .Where(t => t.Subject!.Contains(term) || t.Id.ToString() == term)
                .Select(t => new { id = t.Id, text = $"#{t.Id} - {t.Subject}" })
                .Take(10)
                .ToListAsync();

            return Json(tickets);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var problem = await _db.Problems.FindAsync(id);
            if (problem == null) return NotFound();

            var problemId = problem.Id;
            var problemTitle = problem.Title;
            var locationId = problem.LocationId;

            _db.Problems.Remove(problem);
            await _db.SaveChangesAsync();

            // Log activity
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int.TryParse(userIdString, out int userIdInt);

            _db.ActivityLogs.Add(new ActivityLog
            {
                Action = "Deleted Problem",
                Description = $"Problem #{problemId} '{problemTitle}' was deleted.",
                UserId = userIdInt != 0 ? userIdInt : null,
                LocationId = locationId
            });
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private bool ProblemExists(int id) => _db.Problems.Any(e => e.Id == id);

        private async Task LogActivity(int problemId, string action, string details)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var activity = new ProblemActivity
            {
                ProblemId = problemId,
                Action = action,
                Details = details,
                UserId = userId,
                CreatedAt = ServiceCore.Helpers.CairoTime.Now
            };
            _db.ProblemActivities.Add(activity);
            await _db.SaveChangesAsync();
        }
    }
}

