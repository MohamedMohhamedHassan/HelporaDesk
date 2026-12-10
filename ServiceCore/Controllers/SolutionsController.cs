using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using ServiceCore.Data;
using ServiceCore.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace ServiceCore.Controllers
{
    public class SolutionsController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly ServiceCore.Services.ISharedFileStorage _fileStorage;
        private readonly ServiceCore.Services.IPermissionService _permissionService;
        private readonly ServiceCore.Services.IAccessScopeService _accessScopeService;

        public SolutionsController(
            ServiceCoreDbContext db,
            IWebHostEnvironment env,
            ServiceCore.Services.ISharedFileStorage fileStorage,
            ServiceCore.Services.IPermissionService permissionService,
            ServiceCore.Services.IAccessScopeService accessScopeService)
        {
            _db = db;
            _env = env;
            _fileStorage = fileStorage;
            _permissionService = permissionService;
            _accessScopeService = accessScopeService;
        }

        // GET: Solutions
        public IActionResult Index(string search = "", int? topicId = null, string status = "Published")
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;

            var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var query = _db.Solutions
                .Include(s => s.Topic)
                .Include(s => s.Creator)
                .Include(s => s.Owner)
                .AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var scopeLocations = _accessScopeService.GetAllowedLocationIdsAsync(User, "Solutions").GetAwaiter().GetResult();
                query = scopeLocations.Count == 0 ? query.Where(_ => false) : query.Where(s => s.LocationId.HasValue && scopeLocations.Contains(s.LocationId.Value));
            }

            // Apply Location Filter
            if (userLocationId.HasValue)
            {
                query = query.Where(s => s.LocationId == userLocationId.Value);
            }

            // Admins can see all statuses, regular users only Published
            if (!User.IsInRole("Admin"))
            {
                query = query.Where(s => s.Status == "Published");
                ViewBag.SelectedStatus = "Published";
            }
            else
            {
                if (!string.IsNullOrEmpty(status))
                {
                    query = query.Where(s => s.Status == status);
                    ViewBag.SelectedStatus = status;
                }
                else
                {
                    // For admins, show everything by default if no status specified
                    ViewBag.SelectedStatus = "All";
                }
            }

            // Filter by topic
            if (topicId.HasValue)
            {
                int tId = topicId.Value;
                query = query.Where(s => s.TopicId == tId);
            }

            // Search by title, content, or keywords
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(s =>
                    (s.Title != null && s.Title.Contains(search)) ||
                    (s.Content != null && s.Content.Contains(search)) ||
                    (s.Keywords != null && s.Keywords.Contains(search)));
            }

            var solutions = query
                .OrderByDescending(s => s.CreatedAt)
                .ToList();

            ViewBag.Topics = _db.SolutionTopics.ToList();
            ViewBag.SelectedTopicId = topicId;
            ViewBag.Search = search;

            return View(solutions);
        }

        // GET: Solutions/Dashboard
        [Authorize(Roles = "Admin")]
        public IActionResult Dashboard()
        {
            var totalCount = _db.Solutions.Count();
            var publishedCount = _db.Solutions.Count(s => s.Status == "Published");
            var draftCount = _db.Solutions.Count(s => s.Status == "Draft");
            var pendingCount = _db.Solutions.Count(s => s.Status == "Approved");
            var expiredCount = _db.Solutions.Count(s => s.Status == "Expired");

            var mostViewed = _db.Solutions
                .Include(s => s.Topic)
                .OrderByDescending(s => s.Views)
                .Take(5)
                .ToList();

            var contributors = _db.Solutions
                .Include(s => s.Creator)
                .GroupBy(s => s.Creator!.Name)
                .Select(g => new { Name = g.Key, Count = g.Count() })
                .OrderByDescending(g => g.Count)
                .Take(5)
                .Cast<dynamic>()
                .ToList();

            var needsReview = _db.Solutions
                .Where(s => s.ReviewDate.HasValue && s.ReviewDate.Value <= ServiceCore.Helpers.CairoTime.Now && s.Status != "Expired")
                .Include(s => s.Topic)
                .OrderBy(s => s.ReviewDate)
                .ToList();

            ViewBag.TotalCount = totalCount;
            ViewBag.PublishedCount = publishedCount;
            ViewBag.DraftCount = draftCount;
            ViewBag.PendingCount = pendingCount;
            ViewBag.ExpiredCount = expiredCount;
            ViewBag.MostViewed = mostViewed;
            ViewBag.Contributors = contributors;
            ViewBag.NeedsReview = needsReview;

            return View();
        }

        // GET: Solutions/Details/5
        public IActionResult Details(int id)
        {
            var solution = _db.Solutions
                .Include(s => s.Topic)
                .Include(s => s.Creator)
                .Include(s => s.Owner)
                .Include(s => s.Attachments)
                    .ThenInclude(a => a.User)
                .FirstOrDefault(s => s.Id == id);

            if (solution == null)
                return NotFound();

            // Increment view count
            solution.Views++;
            _db.SaveChanges();

            return View(solution);
        }

        // GET: Solutions/Create
        [Authorize]
        public IActionResult Create(int? ticketId, string? title)
        {
            ViewBag.Topics = _db.SolutionTopics.ToList();
            ViewBag.Users = _db.Users.ToList();

            var model = new Solution();
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdString, out int currentUserId))
            {
                model.OwnerId = currentUserId;
            }

            if (!string.IsNullOrEmpty(title))
            {
                model.Title = title;
            }

            // expose ticketId for the view if needed
            ViewBag.RelatedTicketId = ticketId;
            return View(model);
        }

        // POST: Solutions/Create
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Create(Solution solution, List<IFormFile>? attachments, string? status)
        {
            ModelState.Remove(nameof(solution.Topic));
            ModelState.Remove(nameof(solution.Creator));
            ModelState.Remove(nameof(solution.Owner));

            if (!ModelState.IsValid)
            {
                ViewBag.Topics = _db.SolutionTopics.ToList();
                ViewBag.Users = _db.Users.ToList();
                return View(solution);
            }

            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdString, out int userId))
            {
                return Unauthorized();
            }

            solution.CreatedBy = userId;
            solution.CreatedAt = ServiceCore.Helpers.CairoTime.Now;

            // Auto-set LocationId if not provided
            if (solution.LocationId == null || solution.LocationId == 0)
            {
                var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
                solution.LocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);
            }

            if (!string.IsNullOrEmpty(status))
            {
                solution.Status = status;
            }

            _db.Solutions.Add(solution);
            await _db.SaveChangesAsync();

            // Handle file uploads
            if (attachments != null && attachments.Any())
            {
                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "solutions");
                Directory.CreateDirectory(uploadsFolder);

                foreach (var file in attachments.Take(5)) // Max 5 files
                {
                    if (file.Length > 0 && file.Length <= 10 * 1024 * 1024) // Max 10MB
                    {
                        var fileName = Path.GetFileName(file.FileName);
                        var uniqueFileName = $"{Guid.NewGuid()}_{fileName}";
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        var attachment = new SolutionAttachment
                        {
                            SolutionId = solution.Id,
                            FileName = fileName,
                            FilePath = $"/uploads/solutions/{uniqueFileName}",
                            UploadedAt = ServiceCore.Helpers.CairoTime.Now,
                            UserId = userId
                        };

                        _db.SolutionAttachments.Add(attachment);
                    }
                }

                await _db.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Solutions/Edit/5
        [Authorize]
        public IActionResult Edit(int id)
        {
            var solution = _db.Solutions.FirstOrDefault(s => s.Id == id);
            if (solution == null)
                return NotFound();

            ViewBag.Topics = _db.SolutionTopics.ToList();
            ViewBag.Users = _db.Users.ToList();
            return View(solution);
        }

        // POST: Solutions/Edit/5
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Edit(Solution solution)
        {
            ModelState.Remove(nameof(solution.Topic));
            ModelState.Remove(nameof(solution.Creator));
            ModelState.Remove(nameof(solution.Owner));

            if (!ModelState.IsValid)
            {
                ViewBag.Topics = _db.SolutionTopics.ToList();
                ViewBag.Users = _db.Users.ToList();
                return View(solution);
            }

            var existing = _db.Solutions.Find(solution.Id);
            if (existing == null)
                return NotFound();

            existing.Title = solution.Title;
            existing.Content = solution.Content;
            existing.TopicId = solution.TopicId;
            existing.Keywords = solution.Keywords;
            existing.OwnerId = solution.OwnerId;
            existing.ReviewDate = solution.ReviewDate;
            existing.ExpiryDate = solution.ExpiryDate;

            _db.Solutions.Update(existing);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = solution.Id });
        }

        // POST: Solutions/Approve/5
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Approve(int id)
        {
            var solution = _db.Solutions.Find(id);
            if (solution == null)
                return NotFound();

            solution.Status = "Approved";
            _db.SaveChanges();

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Solutions/Publish/5
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Publish(int id)
        {
            var solution = _db.Solutions.Find(id);
            if (solution == null)
                return NotFound();

            solution.Status = "Published";
            _db.SaveChanges();

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Solutions/Delete/5
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Delete(int id)
        {
            var solution = _db.Solutions.Find(id);
            if (solution == null)
                return NotFound();

            _db.Solutions.Remove(solution);
            _db.SaveChanges();

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> ViewAttachment(int id)
        {
            var attachment = await _db.SolutionAttachments.FindAsync(id);
            if (attachment == null) return NotFound();

            bool canView = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Solutions_ViewAttachment)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Solutions_View)
                || User.IsInRole("Admin");

            if (!canView) return Forbid();

            var physicalPath = _fileStorage.ResolvePhysicalPath(attachment.FilePath);
            if (string.IsNullOrEmpty(physicalPath) || !System.IO.File.Exists(physicalPath))
            {
                return NotFound($"Solution attachment not found on storage: {attachment.FileName}");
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
                _ => "application/octet-stream"
            };

            return PhysicalFile(physicalPath, contentType, attachment.FileName, enableRangeProcessing: true);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAttachment(int id)
        {
            var attachment = await _db.SolutionAttachments.FindAsync(id);
            if (attachment == null) return NotFound();

            bool canDelete = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Solutions_DeleteAttachment)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Solutions_Manage)
                || User.IsInRole("Admin");

            if (!canDelete) return Forbid();

            var solutionId = attachment.SolutionId;
            var fileName = attachment.FileName;

            _fileStorage.DeleteFile(attachment.FilePath);

            _db.SolutionAttachments.Remove(attachment);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Attachment '{fileName}' has been deleted.";
            return RedirectToAction(nameof(Details), new { id = solutionId });
        }
    }
}
