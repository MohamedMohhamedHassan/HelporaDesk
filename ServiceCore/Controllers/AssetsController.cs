using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using ServiceCore.Data;
using ServiceCore.Models;
using ServiceCore.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;

namespace ServiceCore.Controllers
{
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class AssetsController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly ServiceCore.Services.ISharedFileStorage _fileStorage;
        private readonly ServiceCore.Services.IAccessScopeService _accessScopeService;

        public AssetsController(ServiceCoreDbContext db, ServiceCore.Services.ISharedFileStorage fileStorage, ServiceCore.Services.IAccessScopeService accessScopeService)
        {
            _db = db;
            _fileStorage = fileStorage;
            _accessScopeService = accessScopeService;
        }

        public async Task<IActionResult> Index(string search, int? categoryId, int? locationId = null, int? assignedUserId = null, int page = 1, int pageSize = 20)
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;

            var currentUser = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            var userLocationId = currentUser?.LocationId;

            userLocationId = HttpContext.ResolveEffectiveLocationId(userLocationId);

            var query = _db.Assets.Include(a => a.Category).Include(a => a.User).Include(a => a.Location).AsQueryable();
            if (!User.IsInRole("Admin"))
            {
                var scopeLocations = await _accessScopeService.GetAllowedLocationIdsAsync(User, "Assets");
                query = scopeLocations.Count == 0 ? query.Where(_ => false) : query.Where(a => a.LocationId.HasValue && scopeLocations.Contains(a.LocationId.Value));
            }
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(a => (a.Name ?? "").Contains(search) || (a.Tag ?? "").Contains(search));
            if (categoryId.HasValue)
            {
                int catId = categoryId.Value;
                query = query.Where(a => a.CategoryId == catId);
            }
            
            if (locationId.HasValue)
            {
                int locId = locationId.Value;
                query = query.Where(a => a.LocationId == locId);
            }

            if (assignedUserId.HasValue)
            {
                if (assignedUserId.Value == -1)
                {
                    query = query.Where(a => a.UserId == null);
                }
                else
                {
                    int targetUserId = assignedUserId.Value;
                    query = query.Where(a => a.UserId == targetUserId);
                }
            }

            // Visibility rules based on Location and Role
            if (role == "Admin")
            {
                if (userLocationId.HasValue) query = query.Where(a => a.LocationId == userLocationId.Value);
            }
            else if (role == "Agent" || role == "Technical")
            {
                // Agents see everything in their active location
                if (userLocationId.HasValue)
                {
                    query = query.Where(a => a.LocationId == userLocationId.Value);
                }
            }
            else
            {
                // No extra filter; PermissionFilter already enforced Assets_View permission.
            }

            var total = query.Count();
            var items = query.OrderBy(a => a.Name)
                             .Skip((page - 1) * pageSize)
                             .Take(pageSize)
                             .ToList();

            ViewBag.Categories = await _db.AssetCategories.ToListAsync();
            ViewBag.Locations = await _db.Locations.OrderBy(l => l.Name).ToListAsync();
            var usersQuery = _db.Users.AsNoTracking().AsQueryable();
            if (userLocationId.HasValue)
                usersQuery = usersQuery.Where(u => u.LocationId == null || u.LocationId == userLocationId.Value);
            ViewBag.Users = await usersQuery.OrderBy(u => u.Name).ToListAsync();
            
            ViewData["TotalCount"] = total;
            ViewData["Page"] = page;
            ViewData["PageSize"] = pageSize;
            ViewData["Search"] = search;
            ViewData["CategoryId"] = categoryId;
            ViewData["LocationId"] = locationId;
            ViewData["AssignedUserId"] = assignedUserId;

            return View(items);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            int? userLocationId = null;
            if (int.TryParse(userIdString, out int userId))
            {
                var currentUser = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
                userLocationId = currentUser?.LocationId;
            }
            ViewBag.Categories = await _db.AssetCategories.ToListAsync();
            ViewBag.Statuses = await _db.AssetStatuses.OrderBy(s => s.Name).ToListAsync();
            ViewBag.Locations = await _db.Locations.OrderBy(l => l.Name).ToListAsync();
            ViewBag.MonitoringAgents = await _db.MonitoringAgents.OrderBy(a => a.DeviceName).ToListAsync();
            ViewBag.UserLocationId = userLocationId;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Asset asset)
        {
            if (asset.LocationId == null || asset.LocationId == 0)
            {
                var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                int.TryParse(userIdString, out int uid);
                var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == uid);
                asset.LocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _db.AssetCategories.ToListAsync();
                ViewBag.Statuses = await _db.AssetStatuses.OrderBy(s => s.Name).ToListAsync();
                ViewBag.Departments = await _db.Departments.ToListAsync();
                ViewBag.Users = await _db.Users.ToListAsync();
                ViewBag.Locations = await _db.Locations.OrderBy(l => l.Name).ToListAsync();
                return View(asset);
            }
            
            try 
            {
                _db.Assets.Add(asset);
                await _db.SaveChangesAsync();

                // Log activity
                var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                int.TryParse(userIdString, out int userId);

                _db.ActivityLogs.Add(new ActivityLog
                {
                    Action = "Created Asset",
                    Description = $"Asset '{asset.Name}' (Tag: {asset.Tag}) was created.",
                    AssetId = asset.Id,
                    UserId = userId != 0 ? userId : null,
                    LocationId = asset.LocationId
                });
                _db.AssetHistories.Add(new AssetHistory
                {
                    AssetId = asset.Id,
                    Action = "Created",
                    Notes = $"Asset '{asset.Name}' (Tag: {asset.Tag}) was created.",
                    StatusFrom = string.Empty,
                    StatusTo = asset.Status ?? "Available",
                    ChangedBy = User.Identity?.Name ?? "System",
                    ChangeDate = ServiceCore.Helpers.CairoTime.Now
                });
                await _db.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                ModelState.AddModelError(string.Empty, $"Database Save Error: {innerMessage}");
                
                ViewBag.Categories = await _db.AssetCategories.ToListAsync();
                ViewBag.Statuses = await _db.AssetStatuses.OrderBy(s => s.Name).ToListAsync();
                ViewBag.Departments = await _db.Departments.ToListAsync();
                ViewBag.Users = await _db.Users.ToListAsync();
                ViewBag.Locations = await _db.Locations.OrderBy(l => l.Name).ToListAsync();
                return View(asset);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var asset = await _db.Assets.FirstOrDefaultAsync(a => a.Id == id);
            if (asset == null) return NotFound();
            
            ViewBag.Categories = await _db.AssetCategories.ToListAsync();
            ViewBag.Statuses = await _db.AssetStatuses.OrderBy(s => s.Name).ToListAsync();
            ViewBag.Departments = await _db.Departments.ToListAsync();
            ViewBag.Users = await _db.Users.ToListAsync();
            ViewBag.Locations = await _db.Locations.OrderBy(l => l.Name).ToListAsync();
            ViewBag.MonitoringAgents = await _db.MonitoringAgents.OrderBy(a => a.DeviceName).ToListAsync();
            return View(asset);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Asset asset)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _db.AssetCategories.ToListAsync();
                ViewBag.Statuses = await _db.AssetStatuses.OrderBy(s => s.Name).ToListAsync();
                ViewBag.Departments = await _db.Departments.ToListAsync();
                ViewBag.Users = await _db.Users.ToListAsync();
                ViewBag.Locations = await _db.Locations.OrderBy(l => l.Name).ToListAsync();
                return View(asset);
            }

            try 
            {
                // Preserve UserId (assigned user) from DB — editing should not change assignment
                var existingAsset = await _db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == asset.Id);
                if (existingAsset != null)
                {
                    if (existingAsset.UserId != null)
                    {
                        asset.UserId = existingAsset.UserId;
                        // Keep the original status if the asset was assigned to a user
                        asset.Status = existingAsset.Status;
                    }
                    asset.CustodyDocumentName = existingAsset.CustodyDocumentName;
                    asset.CustodyDocumentPath = existingAsset.CustodyDocumentPath;
                    asset.CustodyDocumentSize = existingAsset.CustodyDocumentSize;
                    asset.CustodyDocumentUploadedAt = existingAsset.CustodyDocumentUploadedAt;
                }

                _db.Assets.Update(asset);
                await _db.SaveChangesAsync();

                // Log activity
                var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                int.TryParse(userIdString, out int userIdInt);

                _db.ActivityLogs.Add(new ActivityLog
                {
                    Action = "Updated Asset",
                    Description = $"Asset '{asset.Name}' (Tag: {asset.Tag}) was updated.",
                    AssetId = asset.Id,
                    UserId = userIdInt != 0 ? userIdInt : null,
                    LocationId = asset.LocationId
                });
                _db.AssetHistories.Add(new AssetHistory
                {
                    AssetId = asset.Id,
                    Action = "Updated",
                    Notes = $"Asset '{asset.Name}' (Tag: {asset.Tag}) was updated.",
                    StatusFrom = existingAsset?.Status ?? string.Empty,
                    StatusTo = asset.Status ?? string.Empty,
                    ChangedBy = User.Identity?.Name ?? "System",
                    ChangeDate = ServiceCore.Helpers.CairoTime.Now
                });
                await _db.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                ModelState.AddModelError(string.Empty, $"Database Update Error: {innerMessage}");
                
                ViewBag.Categories = await _db.AssetCategories.ToListAsync();
                ViewBag.Statuses = await _db.AssetStatuses.OrderBy(s => s.Name).ToListAsync();
                ViewBag.Departments = await _db.Departments.ToListAsync();
                ViewBag.Users = await _db.Users.ToListAsync();
                ViewBag.Locations = await _db.Locations.OrderBy(l => l.Name).ToListAsync();
                return View(asset);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var asset = await _db.Assets
                .Include(a => a.Category)
                .Include(a => a.User)
                .Include(a => a.Assignments.OrderByDescending(asg => asg.AssignedDate)).ThenInclude(asg => asg.User)
                .Include(a => a.Maintenances.OrderByDescending(m => m.MaintenanceDate))
                .Include(a => a.Histories.OrderByDescending(h => h.ChangeDate))
                .Include(a => a.Tickets.OrderByDescending(t => t.CreatedAt)).ThenInclude(t => t.Status)
                .Include(a => a.Problems.OrderByDescending(p => p.CreatedAt))
                .FirstOrDefaultAsync(a => a.Id == id);
            
            if (asset == null) return NotFound();

            ViewBag.Users = await _db.Users.OrderBy(u => u.Name).ToListAsync();
            
            return View(asset);
        }

        [HttpPost]
        public async Task<IActionResult> Assign(int assetId, int userId, DateTime startDate, DateTime? endDate, string notes)
        {
            var asset = await _db.Assets.FindAsync(assetId);
            if (asset == null) return NotFound();

            var user = await _db.Users.FindAsync(userId);
            string userName = user?.Name ?? $"User {userId}";

            asset.UserId = userId;
            asset.Status = "In Use";

            var assignment = new AssetAssignment
            {
                AssetId = assetId,
                UserId = userId,
                AssignedDate = startDate,
                ReturnDate = endDate,
                Notes = notes
            };

            var history = new AssetHistory
            {
                AssetId = assetId,
                Action = "Assignment",
                Notes = $"Assigned to {userName}. From {startDate:yyyy-MM-dd} to {(endDate?.ToString("yyyy-MM-dd") ?? "Ongoing")}. {notes}",
                StatusFrom = "Stock",
                StatusTo = "In Use",
                ChangedBy = User.Identity?.Name ?? "System"
            };

            _db.AssetAssignments.Add(assignment);
            _db.AssetHistories.Add(history);
            await _db.SaveChangesAsync();

            // Log global activity
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(userIdString, out int currentUserId);

            _db.ActivityLogs.Add(new ActivityLog
            {
                Action = "Assigned Asset",
                Description = $"Asset '{asset.Name}' was assigned to {userName}.",
                AssetId = asset.Id,
                UserId = currentUserId != 0 ? currentUserId : null,
                LocationId = asset.LocationId
            });
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = assetId });
        }

        [HttpPost]
        public async Task<IActionResult> ReturnAsset(int assetId)
        {
            var asset = await _db.Assets
                .Include(a => a.Assignments)
                .FirstOrDefaultAsync(a => a.Id == assetId);

            if (asset == null) return NotFound();

            // Find the active assignment (one without a return date)
            var activeAssignment = asset.Assignments.OrderByDescending(a => a.AssignedDate).FirstOrDefault(a => a.ReturnDate == null);
            if (activeAssignment != null)
            {
                activeAssignment.ReturnDate = ServiceCore.Helpers.CairoTime.Now;
            }

            string oldStatus = asset.Status ?? "In Use";
            asset.UserId = null;
            asset.Status = "Stock";

            var history = new AssetHistory
            {
                AssetId = assetId,
                Action = "Return",
                Notes = "Asset returned to stock.",
                StatusFrom = oldStatus,
                StatusTo = "Stock",
                ChangedBy = User.Identity?.Name ?? "System"
            };

            _db.AssetHistories.Add(history);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = assetId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadCustodyDoc(int assetId, IFormFile custodyFile)
        {
            var asset = await _db.Assets.FindAsync(assetId);
            if (asset == null) return NotFound();

            if (custodyFile == null || custodyFile.Length == 0)
            {
                TempData["Error"] = "Please select a custody document file to upload.";
                return RedirectToAction(nameof(Details), new { id = assetId });
            }

            if (custodyFile.Length > 10 * 1024 * 1024
                || !FileUploadSecurity.IsAllowedExtension(custodyFile.FileName)
                || !await FileUploadSecurity.HasKnownSignatureAsync(custodyFile))
            {
                TempData["Error"] = "The selected file type or content is not allowed.";
                return RedirectToAction(nameof(Details), new { id = assetId });
            }

            if (!string.IsNullOrEmpty(asset.CustodyDocumentPath))
            {
                _fileStorage.DeleteFile(asset.CustodyDocumentPath);
            }

            var originalName = Path.GetFileName(custodyFile.FileName);
            var ext = Path.GetExtension(originalName);
            var uniqueFileName = $"{Guid.NewGuid()}{ext}";
            // Storage is resolved only through the configured application storage provider.
            // Do not fall back to a legacy server share.
            var sharedAssetsFolder = Path.Combine(_fileStorage.SharedRoot, "assets");
            if (!Directory.Exists(sharedAssetsFolder))
            {
                Directory.CreateDirectory(sharedAssetsFolder);
            }
            var targetPhysicalPath = Path.Combine(sharedAssetsFolder, uniqueFileName);
            using (var stream = new FileStream(targetPhysicalPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await custodyFile.CopyToAsync(stream);
            }

            asset.CustodyDocumentName = originalName;
            asset.CustodyDocumentPath = targetPhysicalPath;
            asset.CustodyDocumentSize = custodyFile.Length;
            asset.CustodyDocumentUploadedAt = ServiceCore.Helpers.CairoTime.Now;

            _db.AssetHistories.Add(new AssetHistory
            {
                AssetId = assetId,
                Action = "Custody Document",
                Notes = $"Uploaded custody document: {originalName}",
                StatusFrom = asset.Status ?? string.Empty,
                StatusTo = asset.Status ?? string.Empty,
                ChangedBy = User.Identity?.Name ?? "System"
            });

            await _db.SaveChangesAsync();
            TempData["Success"] = "Custody document uploaded successfully.";
            return RedirectToAction(nameof(Details), new { id = assetId });
        }

        [HttpGet]
        public async Task<IActionResult> DownloadCustodyDoc(int id)
        {
            var asset = await _db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
            if (asset == null || string.IsNullOrEmpty(asset.CustodyDocumentPath))
                return NotFound("Custody document not found.");

            var physicalPath = _fileStorage.ResolvePhysicalPath(asset.CustodyDocumentPath);
            if (string.IsNullOrEmpty(physicalPath) || !System.IO.File.Exists(physicalPath))
                return NotFound($"Custody document file not found: {asset.CustodyDocumentName}");

            var ext = Path.GetExtension(asset.CustodyDocumentName ?? physicalPath).ToLowerInvariant();
            var contentType = ext switch
            {
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                _ => "application/octet-stream"
            };

            return PhysicalFile(physicalPath, contentType, asset.CustodyDocumentName ?? $"custody-doc-{id}{ext}");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCustodyDoc(int assetId)
        {
            var asset = await _db.Assets.FindAsync(assetId);
            if (asset == null) return NotFound();

            if (!string.IsNullOrEmpty(asset.CustodyDocumentPath))
            {
                _fileStorage.DeleteFile(asset.CustodyDocumentPath);
            }

            var oldName = asset.CustodyDocumentName;
            asset.CustodyDocumentName = null;
            asset.CustodyDocumentPath = null;
            asset.CustodyDocumentSize = null;
            asset.CustodyDocumentUploadedAt = null;

            _db.AssetHistories.Add(new AssetHistory
            {
                AssetId = assetId,
                Action = "Custody Document Deleted",
                Notes = $"Deleted custody document: {oldName}",
                StatusFrom = asset.Status ?? string.Empty,
                StatusTo = asset.Status ?? string.Empty,
                ChangedBy = User.Identity?.Name ?? "System"
            });

            await _db.SaveChangesAsync();
            TempData["Success"] = "Custody document deleted.";
            return RedirectToAction(nameof(Details), new { id = assetId });
        }

        [HttpPost]
        public async Task<IActionResult> LogMaintenance(int assetId, string type, string description, decimal cost)
        {
            var maintenance = new AssetMaintenance
            {
                AssetId = assetId,
                MaintenanceDate = ServiceCore.Helpers.CairoTime.Now,
                Type = type,
                Description = description,
                Cost = cost,
                PerformedBy = User.Identity?.Name
            };

            var history = new AssetHistory
            {
                AssetId = assetId,
                Action = "Maintenance",
                Notes = $"Logged {type} maintenance: {description}. Cost: {cost:C}",
                ChangedBy = User.Identity?.Name
            };

            _db.AssetMaintenances.Add(maintenance);
            _db.AssetHistories.Add(history);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = assetId });
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(string? search, int? categoryId, int? locationId = null, int? assignedUserId = null)
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var role = User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;

            var currentUser = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            var userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var query = _db.Assets
                .Include(a => a.Category)
                .Include(a => a.User)
                .Include(a => a.Department)
                .Include(a => a.Location)
                .Include(a => a.Maintenances)
                .Include(a => a.Tickets).ThenInclude(t => t.Status)
                .Include(a => a.Problems)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(a => (a.Name ?? "").Contains(search) || (a.Tag ?? "").Contains(search));
            if (categoryId.HasValue)
            {
                int catId = categoryId.Value;
                query = query.Where(a => a.CategoryId == catId);
            }
            if (locationId.HasValue)
            {
                int locId = locationId.Value;
                query = query.Where(a => a.LocationId == locId);
            }
            if (assignedUserId.HasValue)
            {
                if (assignedUserId.Value == -1)
                    query = query.Where(a => a.UserId == null);
                else
                {
                    int targetUserId = assignedUserId.Value;
                    query = query.Where(a => a.UserId == targetUserId);
                }
            }

            // Location visibility rules
            if (role == "Admin" || role == "Agent" || role == "Technical")
            {
                if (userLocationId.HasValue)
                {
                    query = query.Where(a => a.LocationId == userLocationId.Value);
                }
            }

            var assets = await query.OrderBy(a => a.Name).ToListAsync();

            // Activity Log
            if (userId != 0)
            {
                _db.ActivityLogs.Add(new ActivityLog
                {
                    Action = "Export/Print",
                    Description = $"User exported {assets.Count} assets to Excel/CSV sheet.",
                    UserId = userId,
                    LocationId = userLocationId,
                    CreatedAt = ServiceCore.Helpers.CairoTime.Now
                });
                await _db.SaveChangesAsync();
            }

            // Generate CSV
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Name,Type,Description,Specifications,Assigned Name,Department,Date,Status,Location,Maintenance Status,Ticket Linked Status,Ticket Problem Status");

            foreach (var a in assets)
            {
                // Name
                var name = a.Name ?? a.Tag ?? "Unnamed Asset";

                // Type
                var type = a.Category?.Name ?? "Uncategorized";

                // Description
                var desc = a.Description ?? a.Notes ?? "N/A";

                // Specifications
                var specParts = new List<string>();
                if (!string.IsNullOrWhiteSpace(a.Model)) specParts.Add($"Model: {a.Model}");
                if (!string.IsNullOrWhiteSpace(a.CPU)) specParts.Add($"CPU: {a.CPU}");
                if (!string.IsNullOrWhiteSpace(a.RAM)) specParts.Add($"RAM: {a.RAM}");
                if (!string.IsNullOrWhiteSpace(a.Storage)) specParts.Add($"Storage: {a.Storage}");
                if (!string.IsNullOrWhiteSpace(a.GraphicsCard)) specParts.Add($"GPU: {a.GraphicsCard}");
                if (!string.IsNullOrWhiteSpace(a.OperatingSystem)) specParts.Add($"OS: {a.OperatingSystem}");
                var specs = specParts.Count > 0 ? string.Join(" | ", specParts) : "N/A";

                // Assigned Name
                var assignedName = a.User != null ? (!string.IsNullOrWhiteSpace(a.User.Name) ? a.User.Name : (a.User.AdUsername ?? a.User.Email)) : "Unassigned";

                // Department: check asset Department, then fallback to assigned user's Department
                var dept = a.Department?.Name ?? (!string.IsNullOrWhiteSpace(a.User?.Department) ? a.User.Department : "N/A");

                // Date
                var dateStr = (a.PurchaseDate ?? a.CreatedAt).ToString("yyyy-MM-dd");

                // Status: when unused or unassigned or Available -> set "Stock"
                string statusStr;
                if (string.IsNullOrWhiteSpace(a.Status) || 
                    a.Status.Equals("Unused", StringComparison.OrdinalIgnoreCase) || 
                    a.Status.Equals("Available", StringComparison.OrdinalIgnoreCase) || 
                    a.UserId == null)
                {
                    statusStr = "Stock";
                }
                else
                {
                    statusStr = a.Status;
                }

                // Location
                var locStr = a.Location?.Name ?? (!string.IsNullOrWhiteSpace(a.SpecificLocation) ? a.SpecificLocation : "Global");

                // Maintenance Status
                var latestMaint = a.Maintenances?.OrderByDescending(m => m.MaintenanceDate).FirstOrDefault();
                string maintStatus;
                if (a.Status != null && a.Status.Equals("Under Maintenance", StringComparison.OrdinalIgnoreCase))
                {
                    maintStatus = latestMaint != null ? $"Under Maintenance ({latestMaint.Type}: {latestMaint.Description})" : "Under Maintenance";
                }
                else if (latestMaint != null)
                {
                    maintStatus = $"{latestMaint.Type} on {latestMaint.MaintenanceDate:yyyy-MM-dd}";
                }
                else
                {
                    maintStatus = "Good (No Maintenance)";
                }

                // Ticket Linked Status
                var openTickets = a.Tickets?.Count(t => t.Status != null && t.Status.Name != "Closed" && t.Status.Name != "Resolved") ?? 0;
                var totalTickets = a.Tickets?.Count ?? 0;
                string ticketLinkedStatus = openTickets > 0 ? $"{openTickets} Open Ticket(s)" : (totalTickets > 0 ? $"All {totalTickets} Resolved" : "No Tickets");

                // Ticket Problem Status
                var openProblems = a.Problems?.Count(p => p.Status != "Closed" && p.Status != "Resolved") ?? 0;
                var totalProblems = a.Problems?.Count ?? 0;
                string ticketProblemStatus = openProblems > 0 ? $"{openProblems} Active Problem(s)" : (totalProblems > 0 ? $"All {totalProblems} Resolved" : "No Problems");

                // Helper to escape CSV cell
                string Escape(string input) => $"\"{input.Replace("\"", "\"\"")}\"";

                sb.AppendLine($"{Escape(name)},{Escape(type)},{Escape(desc)},{Escape(specs)},{Escape(assignedName)},{Escape(dept)},{Escape(dateStr)},{Escape(statusStr)},{Escape(locStr)},{Escape(maintStatus)},{Escape(ticketLinkedStatus)},{Escape(ticketProblemStatus)}");
            }

            var preamble = System.Text.Encoding.UTF8.GetPreamble();
            var contentBytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
            var fullBytes = new byte[preamble.Length + contentBytes.Length];
            Buffer.BlockCopy(preamble, 0, fullBytes, 0, preamble.Length);
            Buffer.BlockCopy(contentBytes, 0, fullBytes, preamble.Length, contentBytes.Length);

            var fileName = $"Assets_Export_{ServiceCore.Helpers.CairoTime.Now:yyyyMMdd_HHmm}.csv";
            return File(fullBytes, "text/csv; charset=utf-8", fileName);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var asset = await _db.Assets.FirstOrDefaultAsync(a => a.Id == id);
            if (asset == null) return NotFound();
            var assetId = asset.Id;
            var assetName = asset.Name;
            var locationId = asset.LocationId;

            _db.Assets.Remove(asset);
            await _db.SaveChangesAsync();

            // Log activity
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(userIdString, out int userIdInt);

            _db.ActivityLogs.Add(new ActivityLog
            {
                Action = "Deleted Asset",
                Description = $"Asset '{assetName}' was deleted.",
                UserId = userIdInt != 0 ? userIdInt : null,
                LocationId = locationId
            });
            await _db.SaveChangesAsync(); // Save log

            return RedirectToAction(nameof(Index));
        }
    }
}

