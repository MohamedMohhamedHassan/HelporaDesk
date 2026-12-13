using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using ServiceCore.Models;
using ServiceCore.Data;
using ServiceCore.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;

namespace ServiceCore.Controllers
{
    public class TicketsController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly ServiceCore.Services.INotificationService _notificationService;
        private readonly ServiceCore.Services.IPermissionService _permissionService;
        private readonly ServiceCore.Services.IEmailService _emailService;
        private readonly IWebHostEnvironment _env;
        private readonly ServiceCore.Services.ISharedFileStorage _fileStorage;
        private readonly ServiceCore.Services.IAccessScopeService _accessScopeService;

        public TicketsController(
            ServiceCoreDbContext db,
            ServiceCore.Services.INotificationService notificationService,
            ServiceCore.Services.IPermissionService permissionService,
            IWebHostEnvironment env,
            ServiceCore.Services.IEmailService emailService,
            ServiceCore.Services.ISharedFileStorage fileStorage,
            ServiceCore.Services.IAccessScopeService accessScopeService)
        {
            _db = db;
            _notificationService = notificationService;
            _permissionService = permissionService;
            _emailService = emailService;
            _env = env;
            _fileStorage = fileStorage;
            _accessScopeService = accessScopeService;
        }

        public async Task<IActionResult> Index(string filter = "", string search = "", string timeFilter = "30", int? locationId = null, int page = 1, int pageSize = 20, string view = "")
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var role = User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;

            // Fetch current user details including LocationId
            var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            var userLocationId = currentUser?.LocationId;

            userLocationId = HttpContext.ResolveEffectiveLocationId(userLocationId);

            var query = _db.Tickets
                .Include(t => t.Status)
                .Include(t => t.Priority)
                .Include(t => t.Category)
                .Include(t => t.Requester)
                .Include(t => t.Assigned)
                .Include(t => t.Contract)
                .Include(t => t.Location)
                .AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var scopeLocations = await _accessScopeService.GetAllowedLocationIdsAsync(User, "Tickets");
                query = scopeLocations.Count == 0 ? query.Where(_ => false) : query.Where(t => t.LocationId.HasValue && scopeLocations.Contains(t.LocationId.Value));
            }

            // Visibility logic via Permissions
            bool canViewAll      = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Tickets_ViewAll);
            bool canViewAssigned = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Tickets_ViewAssigned);
            bool canViewOwn      = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Tickets_ViewOwn);
            bool canFilter       = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Tickets_Filter);

            ViewBag.CanFilter = canFilter;

            if (canViewAll)
            {
                if (userLocationId.HasValue) query = query.Where(t => t.LocationId == userLocationId.Value);
            }
            else if (canViewAssigned && canViewOwn)
            {
                query = query.Where(t => t.AssignedId == userId || t.RequesterId == userId);
            }
            else if (canViewAssigned)
            {
                query = query.Where(t => t.AssignedId == userId);
            }
            else
            {
                query = query.Where(t => t.RequesterId == userId);
            }

            // Admin Global Filter
            if (locationId.HasValue)
            {
                query = query.Where(t => t.LocationId == locationId.Value);
            }

            // If filter is OFF, clear filter parameters
            if (!canFilter)
            {
                timeFilter = "all";
                search = "";
                view = "";
            }

            // Sub-view filtering
            if (view == "myself")
            {
                query = query.Where(t => t.RequesterId == userId);
            }
            else if (view == "assigned")
            {
                query = query.Where(t => t.AssignedId == userId);
            }

            // Apply time filter
            if (!string.IsNullOrEmpty(timeFilter) && timeFilter.ToLower() != "all")
            {
                DateTime cutoff = DateTime.MinValue;
                switch (timeFilter.ToLower())
                {
                    case "30":
                        cutoff = ServiceCore.Helpers.CairoTime.Now.AddDays(-30);
                        break;
                    case "7":
                        cutoff = ServiceCore.Helpers.CairoTime.Now.AddDays(-7);
                        break;
                    case "today":
                    case "1":
                        cutoff = DateTime.Today;
                        break;
                }

                if (cutoff > DateTime.MinValue)
                {
                    query = query.Where(t => t.CreatedAt >= cutoff);
                }
            }

            // Apply search
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(t => (t.Subject != null && t.Subject.Contains(s)) ||
                                         (t.Description != null && t.Description.Contains(s)) ||
                                         (t.Requester != null && t.Requester.Name != null && t.Requester.Name.Contains(s)) ||
                                         (t.Assigned != null && t.Assigned.Name != null && t.Assigned.Name.Contains(s)));
            }

            var total = query.Count();

            var tickets = query
                .OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt)
                .Skip((Math.Max(1, page) - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewData["Tickets"] = tickets;
            ViewData["Filter"] = filter;
            ViewData["Search"] = search;
            ViewData["TimeFilter"] = timeFilter;
            ViewData["LocationId"] = locationId;
            ViewData["View"] = view;
            
            ViewBag.Locations = _db.Locations.OrderBy(l => l.Name).ToList();

            ViewData["Page"] = Math.Max(1, page);
            ViewData["PageSize"] = pageSize;
            ViewData["TotalPages"] = (int)Math.Ceiling(total / (double)pageSize);
            ViewData["TotalCount"] = total;

            return View();
        }

        [HttpGet]
        public IActionResult ExportCsv(string filter = "", string search = "", string timeFilter = "")
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var role = User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;

            // Fetch current user details including LocationId
            var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            var userLocationId = currentUser?.LocationId;

            var query = _db.Tickets
                .Include(t => t.Status)
                .Include(t => t.Priority)
                .Include(t => t.Category)
                .Include(t => t.Requester)
                .Include(t => t.Assigned)
                .Include(t => t.Contract)
                .Include(t => t.Location)
                .AsQueryable();

            if (role == "User" || role == "Member")
            {
                query = query.Where(t => t.RequesterId == userId || (userLocationId.HasValue && t.LocationId == userLocationId.Value));
            }
            else if (role == "Agent" || role == "Technical" || role == "Team Leader")
            {
                query = query.Where(t => t.RequesterId == userId || t.AssignedId == userId || t.AssignedId == null || (userLocationId.HasValue && t.LocationId == userLocationId.Value));
            }

            if (!string.IsNullOrEmpty(timeFilter) && timeFilter.ToLower() != "all")
            {
                DateTime cutoff = DateTime.MinValue;
                switch (timeFilter.ToLower())
                {
                    case "30":
                        cutoff = ServiceCore.Helpers.CairoTime.Now.AddDays(-30);
                        break;
                    case "7":
                        cutoff = ServiceCore.Helpers.CairoTime.Now.AddDays(-7);
                        break;
                    case "today":
                    case "1":
                        cutoff = DateTime.Today;
                        break;
                }

                if (cutoff > DateTime.MinValue)
                {
                    query = query.Where(t => t.CreatedAt >= cutoff);
                }
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(t => (t.Subject != null && t.Subject.Contains(s)) ||
                                         (t.Description != null && t.Description.Contains(s)) ||
                                         (t.Requester != null && t.Requester.Name != null && t.Requester.Name.Contains(s)) ||
                                         (t.Assigned != null && t.Assigned.Name != null && t.Assigned.Name.Contains(s)));
            }

            var list = query.OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt).ToList();

            var sb = new StringBuilder();
            sb.AppendLine("Id,Subject,Status,Priority,Requester,Assigned,CreatedAt,UpdatedAt");
            foreach (var t in list)
            {
                var subject = (t.Subject ?? "").Replace("\"", "\"\"");
                var status = t.Status?.Name ?? "";
                var priority = t.Priority?.Name ?? "";
                var requester = t.Requester?.Name ?? "";
                var assigned = t.Assigned?.Name ?? "";
                var created = t.CreatedAt.ToString("o");
                var updated = (t.UpdatedAt ?? t.CreatedAt).ToString("o");
                sb.AppendLine($"{t.Id},\"{subject}\",{status},{priority},\"{requester}\",\"{assigned}\",{created},{updated}");
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/csv", $"tickets_{ServiceCore.Helpers.CairoTime.Now:yyyyMMddHHmm}.csv");
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var ticket = _db.Tickets
                .Include(t => t.Status)
                .Include(t => t.Priority)
                .Include(t => t.Category)
                .Include(t => t.Requester)
                .Include(t => t.Assigned)
                .Include(t => t.Asset)
                .Include(t => t.Contract)
                    .ThenInclude(c => c!.AssignedTo)
                .Include(t => t.Comments)
                    .ThenInclude(c => c.User)
                .Include(t => t.Attachments)
                    .ThenInclude(a => a.User)
                .Include(t => t.LinkedTo)
                    .ThenInclude(l => l.SourceTicket)
                        .ThenInclude(st => st!.Status)
                .Include(t => t.LinkedFrom)
                    .ThenInclude(l => l.TargetTicket)
                        .ThenInclude(tt => tt!.Status)
                .FirstOrDefault(t => t.Id == id);

            if (ticket == null) return NotFound();

            // Get related solutions based on category and keywords
            var categoryName = ticket.Category?.Name?.ToLower() ?? "";
            var keywords = (ticket.Subject + " " + ticket.Description)?.ToLower() ?? "";

            var relatedSolutions = _db.Solutions
                .Include(s => s.Topic)
                .Where(s => s.Status == "Published")
                .Where(s =>
                    (s.Topic != null && categoryName.Contains(s.Topic.Name.ToLower())) ||
                    (s.Title != null && keywords.Contains(s.Title.ToLower())) ||
                    (s.Keywords != null && keywords.Contains(s.Keywords.ToLower())))
                .OrderByDescending(s => s.Views)
                .Take(5)
                .ToList();

            ViewBag.RelatedSolutions = relatedSolutions;

            return View(ticket);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var ticket = _db.Tickets.FirstOrDefault(t => t.Id == id);
            if (ticket == null) return NotFound();

            ViewBag.Statuses = _db.TicketStatuses.ToList();
            ViewBag.Priorities = _db.TicketPriorities.ToList();

            // Hierarchical Categories
            var allCategories = _db.TicketCategories.Include(c => c.Children).ToList();
            var flatCategories = new List<dynamic>();
            foreach (var root in allCategories.Where(c => c.ParentId == null).OrderBy(c => c.Name))
            {
                FlattenCategories(root, flatCategories, 0);
            }
            ViewBag.Categories = flatCategories;

            ViewBag.Users = _db.Users.ToList();
            ViewBag.UserAssets = _db.Assets.Where(a => a.UserId == ticket.RequesterId).ToList();
            // Show contracts assigned to the requester OR matching their location OR global contracts
            var _editRequester = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == ticket.RequesterId);
            ViewBag.Contracts = _db.Contracts
                .Where(c => c.Status == "Active" && (
                    c.AssignedToId == ticket.RequesterId ||
                    c.LocationId == null ||
                    c.LocationId == _editRequester!.LocationId))
                .ToList();
            ViewBag.Locations = _db.Locations.OrderBy(l => l.Name).ToList();

            return View(ticket);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Ticket ticket)
        {
            ModelState.Remove(nameof(ticket.Status));
            ModelState.Remove(nameof(ticket.Priority));
            ModelState.Remove(nameof(ticket.Category));
            ModelState.Remove(nameof(ticket.Requester));
            ModelState.Remove(nameof(ticket.Assigned));
            ModelState.Remove(nameof(ticket.Asset));

            if (!ModelState.IsValid)
            {
                ViewBag.Statuses = _db.TicketStatuses.ToList();
                ViewBag.Priorities = _db.TicketPriorities.ToList();

                // Hierarchical Categories
                var allCategories = _db.TicketCategories.Include(c => c.Children).ToList();
                var flatCategories = new List<dynamic>();
                foreach (var root in allCategories.Where(c => c.ParentId == null).OrderBy(c => c.Name))
                {
                    FlattenCategories(root, flatCategories, 0);
                }
                ViewBag.Categories = flatCategories;

                ViewBag.Users = _db.Users.ToList();
                var existingTicket = _db.Tickets.AsNoTracking().FirstOrDefault(t => t.Id == ticket.Id);
                int reqId = existingTicket?.RequesterId ?? 0;
                ViewBag.UserAssets = _db.Assets.Where(a => a.UserId == reqId).ToList();
                // Only show contracts for the requester's location (or global contracts)
                var _postEditRequester = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == reqId);
                ViewBag.Contracts = _db.Contracts.Where(c => c.Status == "Active" && (c.LocationId == null || c.LocationId == _postEditRequester!.LocationId)).ToList();
                ViewBag.Locations = _db.Locations.OrderBy(l => l.Name).ToList();

                return View(ticket);
            }

            var existing = _db.Tickets.Find(ticket.Id);
            if (existing == null) return NotFound();

            // Recalculate Due Date if priority changed
            if (existing.PriorityId != ticket.PriorityId)
            {
                var newPriority = _db.TicketPriorities.Find(ticket.PriorityId);
                if (newPriority != null)
                {
                    existing.CalculateDueDate(newPriority);
                }
            }

            // Set ResolutionDate if status changed to Closed
            var closedStatus = _db.TicketStatuses.FirstOrDefault(s => s.Name == "Closed");
            if (closedStatus != null && ticket.StatusId == closedStatus.Id && existing.StatusId != closedStatus.Id)
            {
                existing.ResolutionDate = ServiceCore.Helpers.CairoTime.Now;
            }
            else if (closedStatus != null && ticket.StatusId != closedStatus.Id && existing.StatusId == closedStatus.Id)
            {
                existing.ResolutionDate = null; // Reopened
            }

            existing.Subject = ticket.Subject;
            existing.Description = ticket.Description;
            existing.StatusId = ticket.StatusId;
            existing.PriorityId = ticket.PriorityId;
            existing.CategoryId = ticket.CategoryId;
            existing.AssignedId = ticket.AssignedId;
            existing.AssetId = ticket.AssetId;
            existing.ContractId = ticket.ContractId;
            existing.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;

            _db.Tickets.Update(existing);
            _db.SaveChanges();

            // Log activity
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(userIdString, out int userIdInt);

            _db.ActivityLogs.Add(new ActivityLog
            {
                Action = "Updated Ticket",
                Description = $"Ticket #{existing.Id} '{existing.Subject}' was updated.",
                TicketId = existing.Id,
                UserId = userIdInt != 0 ? userIdInt : null,
                LocationId = existing.LocationId
            });
            _db.SaveChanges(); // Save log

            await _notificationService.NotifyTicketUpdateAsync(existing.Id, $"Ticket #{existing.Id} was updated by a user.");

            return RedirectToAction(nameof(Details), new { id = ticket.Id });
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> AddComment(int ticketId, string content, List<IFormFile>? commentFiles = null)
        {
            if (string.IsNullOrWhiteSpace(content))
                return RedirectToAction(nameof(Details), new { id = ticketId });

            var ticket = _db.Tickets.Find(ticketId);
            if (ticket == null) return NotFound();

            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdString, out int userId))
            {
                return Unauthorized();
            }

            var comment = new TicketComment
            {
                TicketId = ticketId,
                Content = content,
                CreatedAt = ServiceCore.Helpers.CairoTime.Now,
                UserId = userId
            };

            _db.TicketComments.Add(comment);

            // Update ticket timestamp
            ticket.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
            _db.Tickets.Update(ticket);

            _db.SaveChanges();

            // Log activity
            _db.ActivityLogs.Add(new ActivityLog
            {
                Action = "New Comment",
                Description = $"New comment on Ticket #{ticketId}.",
                TicketId = ticketId,
                UserId = userId,
                LocationId = ticket.LocationId
            });
            _db.SaveChanges(); // Save log

            await _notificationService.NotifyNewCommentAsync(ticket.Id, comment.Id);

            return RedirectToAction(nameof(Details), new { id = ticketId });
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> UploadToTicket(int ticketId, List<IFormFile> files)
        {
            var ticket = _db.Tickets.Find(ticketId);
            if (ticket == null) return NotFound();
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdString, out int userId)) return Unauthorized();
            if (files != null && files.Any()) {
                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "tickets");
                try { Directory.CreateDirectory(uploadsFolder); } catch { }
                foreach (var file in files.Take(5)) {
                    if (file.Length > 0 && file.Length <= 10 * 1024 * 1024
                        && FileUploadSecurity.IsAllowedExtension(file.FileName)
                        && await FileUploadSecurity.HasKnownSignatureAsync(file)) {
                        var fileName = Path.GetFileName(file.FileName);
                        var uniqueFileName = $"{Guid.NewGuid()}_{fileName}";
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                        using (var stream = new FileStream(filePath, FileMode.Create)) { await file.CopyToAsync(stream); }
                        _db.TicketAttachments.Add(new TicketAttachment {
                            TicketId = ticketId, FileName = fileName,
                            FilePath = $"/uploads/tickets/{uniqueFileName}",
                            UploadedAt = ServiceCore.Helpers.CairoTime.Now, UserId = userId
                        });
                    }
                }
                ticket.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
                _db.Tickets.Update(ticket);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Details), new { id = ticketId });
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            var ticket = _db.Tickets.FirstOrDefault(t => t.Id == id);
            if (ticket == null) return NotFound();

            var ticketId = ticket.Id;
            var ticketSubject = ticket.Subject;
            var locationId = ticket.LocationId;

            // Remove child records to avoid FK constraint violations
            var relatedLogs = _db.ActivityLogs.Where(a => a.TicketId == id).ToList();
            if (relatedLogs.Any()) _db.ActivityLogs.RemoveRange(relatedLogs);

            var relatedComments = _db.TicketComments.Where(c => c.TicketId == id).ToList();
            if (relatedComments.Any()) _db.TicketComments.RemoveRange(relatedComments);

            var relatedAttachments = _db.TicketAttachments.Where(a => a.TicketId == id).ToList();
            if (relatedAttachments.Any()) _db.TicketAttachments.RemoveRange(relatedAttachments);

            var relatedLinks = _db.TicketLinks.Where(l => l.SourceTicketId == id || l.TargetTicketId == id).ToList();
            if (relatedLinks.Any()) _db.TicketLinks.RemoveRange(relatedLinks);

            _db.Tickets.Remove(ticket);
            _db.SaveChanges();

            // Log activity
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(userIdString, out int userIdInt);

            _db.ActivityLogs.Add(new ActivityLog
            {
                Action = "Deleted Ticket",
                Description = $"Ticket #{ticketId} '{ticketSubject}' was deleted.",
                UserId = userIdInt != 0 ? userIdInt : null,
                LocationId = locationId
            });
            _db.SaveChanges(); // Save log

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public IActionResult Create()
        {
            // Hierarchical Categories
            var allCategories = _db.TicketCategories.Include(c => c.Children).ToList();
            var flatCategories = new List<dynamic>();
            foreach (var root in allCategories.Where(c => c.ParentId == null).OrderBy(c => c.Name))
            {
                FlattenCategories(root, flatCategories, 0);
            }
            ViewBag.Categories = flatCategories;

            ViewBag.Priorities = _db.TicketPriorities.ToList();
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdString, out int userId))
            {
                ViewBag.UserAssets = _db.Assets.Where(a => a.UserId == userId).ToList();
                var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
                ViewBag.UserLocationId = currentUser?.LocationId;
                // Show contracts assigned to this user OR matching their location OR global
                ViewBag.Contracts = _db.Contracts.Where(c => c.Status == "Active" && (
                    c.AssignedToId == userId ||
                    c.LocationId == null ||
                    c.LocationId == currentUser!.LocationId)).ToList();
            }
            else
            {
                ViewBag.UserAssets = new List<Asset>();
                ViewBag.UserLocationId = null;
                ViewBag.Contracts = _db.Contracts.Where(c => c.Status == "Active" && c.LocationId == null).ToList();
            }

            ViewBag.Locations = _db.Locations.OrderBy(l => l.Name).ToList();

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Ticket ticket, List<IFormFile>? attachments)
        {
            // Remove navigation properties and admin-only fields from validation
            ModelState.Remove(nameof(ticket.Status));
            ModelState.Remove(nameof(ticket.Priority)); 
            ModelState.Remove(nameof(ticket.Category));
            ModelState.Remove(nameof(ticket.Requester));
            ModelState.Remove(nameof(ticket.Assigned));
            ModelState.Remove(nameof(ticket.Asset));

            if (!ModelState.IsValid)
            {
                // Hierarchical Categories
                var allCategories = _db.TicketCategories.Include(c => c.Children).ToList();
                var flatCategories = new List<dynamic>();
                foreach (var root in allCategories.Where(c => c.ParentId == null).OrderBy(c => c.Name))
                {
                    FlattenCategories(root, flatCategories, 0);
                }
                ViewBag.Categories = flatCategories;
                ViewBag.Priorities = _db.TicketPriorities.ToList();
                var uidStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(uidStr, out int uid))
                {
                    ViewBag.UserAssets = _db.Assets.Where(a => a.UserId == uid).ToList();
                    var _createUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == uid);
                    // Only show contracts for the user's location (or global contracts)
                    ViewBag.Contracts = _db.Contracts.Where(c => c.Status == "Active" && (c.LocationId == null || c.LocationId == _createUser!.LocationId)).ToList();
                }
                else
                {
                    ViewBag.UserAssets = new List<Asset>();
                    ViewBag.Contracts = _db.Contracts.Where(c => c.Status == "Active" && c.LocationId == null).ToList();
                }
                ViewBag.Locations = _db.Locations.OrderBy(l => l.Name).ToList();
                
                return View(ticket);
            }

            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdString, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            ticket.RequesterId = userId;
            ticket.CreatedAt = ServiceCore.Helpers.CairoTime.Now;

            // Auto-set LocationId using centralized helper
            if (ticket.LocationId == null || ticket.LocationId == 0)
            {
                var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
                ticket.LocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);
            }

            // Default Status to "Open" or "New"
            var openStatus = _db.TicketStatuses.FirstOrDefault(s => s.Name == "Open" || s.Name == "New");
            ticket.StatusId = openStatus?.Id ?? 1;

            // Calculate SLA Due Date
            var priority = await _db.TicketPriorities.FindAsync(ticket.PriorityId);
            if (priority != null)
            {
                ticket.CalculateDueDate(priority);
            }

            // Auto-Assignment Logic
            if (ticket.AssignedId == null)
            {
                AutoAssignTicket(ticket);
            }

            _db.Tickets.Add(ticket);
            await _db.SaveChangesAsync();

            // Handle file uploads
            if (attachments != null && attachments.Any())
            {
                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "tickets");
                try {
                    Directory.CreateDirectory(uploadsFolder);
                } catch (UnauthorizedAccessException) { }

                foreach (var file in attachments.Take(5)) // Max 5 files
                {
                    if (file.Length > 0 && file.Length <= 10 * 1024 * 1024
                        && FileUploadSecurity.IsAllowedExtension(file.FileName)
                        && await FileUploadSecurity.HasKnownSignatureAsync(file)) // Max 10MB
                    {
                        var fileName = Path.GetFileName(file.FileName);
                        var uniqueFileName = $"{Guid.NewGuid()}_{fileName}";
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        var attachment = new TicketAttachment
                        {
                            TicketId = ticket.Id,
                            FileName = fileName,
                            FilePath = $"/uploads/tickets/{uniqueFileName}",
                            UploadedAt = ServiceCore.Helpers.CairoTime.Now,
                            UserId = userId
                        };

                        _db.TicketAttachments.Add(attachment);
                    }
                }
                await _db.SaveChangesAsync();
            }

            // General Notification
            await _notificationService.NotifyTicketUpdateAsync(ticket.Id, $"New ticket created by user.");

            // Send email
            try 
            {
                var priorityName = priority?.Name ?? "N/A";
                var category = await _db.TicketCategories.FindAsync(ticket.CategoryId);
                var categoryName = category?.Name ?? "N/A";
                var requesterName = User.Identity?.Name ?? "Unknown";

                string emailBody = $@"
                    <div style='font-family: Arial, sans-serif; padding: 20px;'>
                        <h2>New Ticket Created: #{ticket.Id}</h2>
                        <p><strong>Subject:</strong> {ticket.Subject}</p>
                        <p><strong>Requester:</strong> {requesterName}</p>
                        <p><strong>Priority:</strong> {priorityName}</p>
                        <p><strong>Category:</strong> {categoryName}</p>
                        <p><strong>Created At:</strong> {ticket.CreatedAt}</p>
                        <hr />
                        <h3>Description</h3>
                        <p>{ticket.Description}</p>
                        <br />
                        <p><a href='{HttpContext.Request.Scheme}://{HttpContext.Request.Host}/Tickets/Details/{ticket.Id}' style='padding: 10px 15px; background-color: #0d6efd; color: white; text-decoration: none; border-radius: 5px;'>View Ticket</a></p>
                    </div>
                ";
                
                var toEmail = "support.sggroup@gmail.com";
                if (ticket.AssignedId != null)
                {
                    var assignedUser = await _db.Users.FindAsync(ticket.AssignedId);
                    if (assignedUser != null && !string.IsNullOrEmpty(assignedUser.Email))
                    {
                        toEmail = assignedUser.Email;
                    }
                }

                await _emailService.SendEmailAsync(toEmail, $"New Ticket #{ticket.Id}: {ticket.Subject}", emailBody);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to send email: {ex.Message}");
            }

            // Log activity
            _db.ActivityLogs.Add(new ActivityLog
            {
                Action = "Created Ticket",
                Description = $"Ticket #{ticket.Id} '{ticket.Subject}' was created.",
                TicketId = ticket.Id,
                UserId = userId,
                LocationId = ticket.LocationId
            });
            await _db.SaveChangesAsync(); // Save log

            return RedirectToAction(nameof(Index));
        }

        private void AutoAssignTicket(Ticket ticket)
        {
            var agents = _db.Users
                .Where(u => u.IsActive && u.AutoAssignEnabled && (u.Role == "Agent" || u.Role == "Technical" || u.Role == "Team Leader" || u.Role == "Admin"))
                .Select(u => new 
                {
                    User = u,
                    ActiveTicketCount = _db.Tickets.Count(t => t.AssignedId == u.Id && t.Status.Name != "Closed" && t.Status.Name != "Resolved")
                })
                .OrderBy(a => a.ActiveTicketCount)
                .ToList();

            var bestAgent = agents.FirstOrDefault();
            if (bestAgent != null)
            {
                ticket.AssignedId = bestAgent.User.Id;
            }
        }

        [HttpPost]
        public async Task<IActionResult> LinkTickets(int sourceTicketId, int targetTicketId, string linkType)
        {
            if (sourceTicketId == targetTicketId)
                return BadRequest("Cannot link a ticket to itself.");

            var exists = await _db.TicketLinks.AnyAsync(l => 
                (l.SourceTicketId == sourceTicketId && l.TargetTicketId == targetTicketId) ||
                (l.SourceTicketId == targetTicketId && l.TargetTicketId == sourceTicketId));

            if (exists)
                return BadRequest("These tickets are already linked.");

            var link = new TicketLink
            {
                SourceTicketId = sourceTicketId,
                TargetTicketId = targetTicketId,
                LinkType = linkType,
                CreatedAt = ServiceCore.Helpers.CairoTime.Now
            };

            _db.TicketLinks.Add(link);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = sourceTicketId });
        }

        [HttpGet]
        public async Task<IActionResult> GetLinkableTickets(int currentTicketId, string term)
        {
            var tickets = await _db.Tickets
                .Where(t => t.Id != currentTicketId && 
                           ((t.Subject != null && t.Subject.Contains(term)) || t.Id.ToString() == term))
                .Select(t => new { id = t.Id, text = $"#{t.Id} - {t.Subject}" })
                .Take(10)
                .ToListAsync();

            return Json(tickets);
        }

        [HttpPost]
        public async Task<IActionResult> RemoveLink(int linkId, int returnTicketId)
        {
            var link = await _db.TicketLinks.FindAsync(linkId);
            if (link != null)
            {
                _db.TicketLinks.Remove(link);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Details), new { id = returnTicketId });
        }

        [HttpGet]
        public async Task<IActionResult> ViewAttachment(int id)
        {
            var attachment = await _db.TicketAttachments
                .Include(a => a.Ticket)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (attachment == null) return NotFound();

            bool canView = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Tickets_ViewAttachment)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Tickets_View)
                || User.IsInRole("Admin");

            if (!canView) return Forbid();

            var physicalPath = _fileStorage.ResolvePhysicalPath(attachment.FilePath);
            if (string.IsNullOrEmpty(physicalPath) || !System.IO.File.Exists(physicalPath))
            {
                // Fallback check in local wwwroot directly
                var localCandidate = Path.Combine(_env.WebRootPath, attachment.FilePath.TrimStart('/', '\\'));
                if (System.IO.File.Exists(localCandidate))
                {
                    physicalPath = localCandidate;
                }
                else
                {
                    return NotFound($"Attachment file not found: {attachment.FileName}");
                }
            }

            var ext = Path.GetExtension(attachment.FileName).ToLowerInvariant();
            var contentType = ext switch
            {
                ".pdf" => "application/pdf",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".txt" => "text/plain",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".xls" => "application/vnd.ms-excel",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".zip" => "application/zip",
                ".rar" => "application/x-rar-compressed",
                _ => "application/octet-stream"
            };

            Response.Headers["Content-Disposition"] = $"inline; filename=\"{Uri.EscapeDataString(attachment.FileName)}\"";
            return PhysicalFile(physicalPath, contentType, enableRangeProcessing: true);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAttachment(int id)
        {
            var attachment = await _db.TicketAttachments
                .Include(a => a.Ticket)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (attachment == null) return NotFound();

            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(userIdString, out int userId);

            bool canDelete = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Tickets_DeleteAttachment)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Tickets_Manage)
                || User.IsInRole("Admin")
                || (attachment.UserId == userId && userId > 0);

            if (!canDelete) return Forbid();

            var ticketId = attachment.TicketId;
            var fileName = attachment.FileName;

            // Delete physical file via SharedFileStorage and local fallback
            try
            {
                _fileStorage.DeleteFile(attachment.FilePath);
                var localCandidate = Path.Combine(_env.WebRootPath, attachment.FilePath.TrimStart('/', '\\'));
                if (System.IO.File.Exists(localCandidate))
                {
                    System.IO.File.Delete(localCandidate);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting ticket attachment file: {ex.Message}");
            }

            _db.TicketAttachments.Remove(attachment);

            // Log activity
            _db.ActivityLogs.Add(new ActivityLog
            {
                Action = "Deleted Attachment",
                Description = $"Deleted attachment '{fileName}' from Ticket #{ticketId}.",
                TicketId = ticketId,
                UserId = userId != 0 ? userId : null,
                LocationId = attachment.Ticket?.LocationId,
                CreatedAt = ServiceCore.Helpers.CairoTime.Now
            });

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Attachment '{fileName}' deleted.";
            return RedirectToAction(nameof(Details), new { id = ticketId });
        }

        private void FlattenCategories(TicketCategory category, List<dynamic> list, int level)
        {
            list.Add(new { Id = category.Id, Name = new string('\u00A0', level * 4) + (level > 0 ? "└─ " : "") + category.Name });
            if (category.Children != null)
            {
                foreach (var child in category.Children.OrderBy(c => c.Name))
                {
                    FlattenCategories(child, list, level + 1);
                }
            }
        }
    }
}

