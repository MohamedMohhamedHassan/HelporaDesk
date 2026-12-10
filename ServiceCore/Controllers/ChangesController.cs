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
    public class ChangesController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly ServiceCore.Services.IAccessScopeService _accessScopeService;

        public ChangesController(ServiceCoreDbContext db, ServiceCore.Services.IAccessScopeService accessScopeService)
        {
            _db = db;
            _accessScopeService = accessScopeService;
        }

        public async Task<IActionResult> Index(string search = "", string status = "", string type = "")
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;

            var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var query = _db.ChangeRequests
                .Include(c => c.RequestedBy)
                .Include(c => c.AssignedTo)
                .Include(c => c.Category)
                .AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var scopeLocations = await _accessScopeService.GetAllowedLocationIdsAsync(User, "Changes");
                query = scopeLocations.Count == 0 ? query.Where(_ => false) : query.Where(c => c.LocationId.HasValue && scopeLocations.Contains(c.LocationId.Value));
            }

            // Apply Location Filter
            if (role == "Admin")
            {
                if (userLocationId.HasValue) query = query.Where(c => c.LocationId == userLocationId.Value);
            }
            else if (role == "Agent" || role == "Technical")
            {
                if (userLocationId.HasValue) 
                    query = query.Where(c => c.LocationId == userLocationId.Value || c.RequestedById == userId || c.AssignedToId == userId);
                else
                    query = query.Where(c => c.RequestedById == userId || c.AssignedToId == userId);
            }
            else
            {
                query = query.Where(c => c.RequestedById == userId || (userLocationId.HasValue && c.LocationId == userLocationId.Value));
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(c => c.Title.Contains(search) || c.Description.Contains(search));
            }

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(c => c.Status == status);
            }

            if (!string.IsNullOrEmpty(type))
            {
                query = query.Where(c => c.Type == type);
            }

            var changes = await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
            
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.Type = type;

            return View(changes);
        }

        public async Task<IActionResult> Details(int id)
        {
            var change = await _db.ChangeRequests
                .Include(c => c.Category)
                .Include(c => c.RequestedBy)
                .Include(c => c.AssignedTo)
                .Include(c => c.Approvals)
                    .ThenInclude(a => a.Approver)
                .Include(c => c.Tasks)
                    .ThenInclude(t => t.AssignedTo)
                .Include(c => c.Activities)
                    .ThenInclude(a => a.User)
                .Include(c => c.LinkedAssets)
                    .ThenInclude(la => la.Asset)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (change == null) return NotFound();

            ViewBag.Users = await _db.Users.Where(u => u.IsActive).ToListAsync();
            return View(change);
        }

        public IActionResult Create()
        {
            ViewBag.Categories = _db.TicketCategories.ToList();
            ViewBag.Users = _db.Users.Where(u => u.IsActive).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ChangeRequest change)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            change.RequestedById = userId;
            change.CreatedAt = ServiceCore.Helpers.CairoTime.Now;
            change.Status = "Draft";

            if (ModelState.IsValid)
            {
                // Auto-set LocationId if not provided
                if (change.LocationId == null || change.LocationId == 0)
                {
                    var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
                    change.LocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);
                }

                _db.Add(change);
                await _db.SaveChangesAsync();

                await LogActivity(change.Id, "Created", "Change request was initiated as Draft.");
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Categories = _db.TicketCategories.ToList();
            ViewBag.Users = _db.Users.Where(u => u.IsActive).ToList();
            return View(change);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var change = await _db.ChangeRequests.FindAsync(id);
            if (change == null) return NotFound();

            ViewBag.Categories = _db.TicketCategories.ToList();
            ViewBag.Users = _db.Users.Where(u => u.IsActive).ToListAsync();
            return View(change);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ChangeRequest change)
        {
            if (id != change.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    change.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
                    _db.Update(change);
                    await _db.SaveChangesAsync();
                    await LogActivity(id, "Updated", "Change request details were updated.");
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ChangeExists(change.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Details), new { id = change.Id });
            }
            return View(change);
        }

        [HttpPost]
        public async Task<IActionResult> Submit(int id)
        {
            var change = await _db.ChangeRequests.FindAsync(id);
            if (change == null) return NotFound();

            change.Status = "Submitted";
            change.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
            await _db.SaveChangesAsync();

            await LogActivity(id, "Submitted", "Change request was submitted for review.");
            return RedirectToAction(nameof(Details), new { id = id });
        }

        [HttpPost]
        public async Task<IActionResult> AddApproval(int changeId, int approverId)
        {
            var approval = new ChangeApproval
            {
                ChangeRequestId = changeId,
                ApproverId = approverId,
                Status = "Pending"
            };
            _db.ChangeApprovals.Add(approval);
            await _db.SaveChangesAsync();

            await LogActivity(changeId, "Approval Requested", $"Approval requested from analyst ID {approverId}.");
            return RedirectToAction(nameof(Details), new { id = changeId });
        }

        [HttpPost]
        public async Task<IActionResult> ActionApproval(int approvalId, string status, string comments)
        {
            var approval = await _db.ChangeApprovals.FindAsync(approvalId);
            if (approval == null) return NotFound();

            approval.Status = status;
            approval.Comments = comments;
            approval.ActionedAt = ServiceCore.Helpers.CairoTime.Now;
            await _db.SaveChangesAsync();

            await LogActivity(approval.ChangeRequestId, $"Approval {status}", $"Approval was {status.ToLower()} by the reviewer.");

            // If all approved, move status?
            var change = await _db.ChangeRequests.Include(c => c.Approvals).FirstAsync(c => c.Id == approval.ChangeRequestId);
            if (change.Approvals.All(a => a.Status == "Approved"))
            {
                change.Status = "Approved";
                await _db.SaveChangesAsync();
                await LogActivity(change.Id, "Status Changed", "All approvals received. Change moved to Approved status.");
            }
            else if (status == "Rejected")
            {
                change.Status = "Rejected";
                await _db.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), new { id = approval.ChangeRequestId });
        }

        [HttpPost]
        public async Task<IActionResult> AddTask(int changeId, string description, int? assignedToId, DateTime? dueDate)
        {
            var task = new ChangeTask
            {
                ChangeRequestId = changeId,
                Description = description,
                AssignedToId = assignedToId,
                DueDate = dueDate,
                Status = "Pending"
            };
            _db.ChangeTasks.Add(task);
            await _db.SaveChangesAsync();

            await LogActivity(changeId, "Task Added", $"Implementation task added: {description}");
            return RedirectToAction(nameof(Details), new { id = changeId });
        }

        [HttpPost]
        public async Task<IActionResult> CompleteTask(int taskId)
        {
            var task = await _db.ChangeTasks.FindAsync(taskId);
            if (task == null) return NotFound();

            task.Status = "Completed";
            task.CompletedAt = ServiceCore.Helpers.CairoTime.Now;
            await _db.SaveChangesAsync();

            await LogActivity(task.ChangeRequestId, "Task Completed", $"Task completed: {task.Description}");
            return RedirectToAction(nameof(Details), new { id = task.ChangeRequestId });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var change = await _db.ChangeRequests.FindAsync(id);
            if (change == null) return NotFound();

            change.Status = status;
            change.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
            
            if (status == "Closed") change.ClosedAt = ServiceCore.Helpers.CairoTime.Now;
            if (status == "In Progress") change.ActualStartDate = ServiceCore.Helpers.CairoTime.Now;
            if (status == "Implemented") change.ActualEndDate = ServiceCore.Helpers.CairoTime.Now;

            await _db.SaveChangesAsync();
            await LogActivity(id, "Status Updated", $"Workflow status changed to {status}.");

            return RedirectToAction(nameof(Details), new { id = id });
        }

        private bool ChangeExists(int id) => _db.ChangeRequests.Any(e => e.Id == id);

        private async Task LogActivity(int changeId, string action, string details)
        {
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdString == null) return;
            var userId = int.Parse(userIdString);
            
            var activity = new ChangeActivity
            {
                ChangeRequestId = changeId,
                UserId = userId,
                Action = action,
                Details = details,
                CreatedAt = ServiceCore.Helpers.CairoTime.Now
            };
            _db.ChangeActivities.Add(activity);
            await _db.SaveChangesAsync();
        }
    }
}

