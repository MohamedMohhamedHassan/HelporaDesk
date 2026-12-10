using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;
using System.Security.Claims;
using System.Linq;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class SearchController : Controller
    {
        private readonly ServiceCoreDbContext _context;

        public SearchController(ServiceCoreDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string q)
        {
            var vm = new SearchViewModel { Query = q ?? "" };

            if (string.IsNullOrWhiteSpace(q))
            {
                return View(vm);
            }

            var query = q.Trim().ToLower();
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            bool isAdmin = User.IsInRole("Admin");

            // 1. Projects
            var projects = await _context.Projects
                .Include(p => p.TeamMembers)
                .Include(p => p.FollowUpMembers)
                .Include(p => p.ExecutiveMembers)
                .Where(p => p.Name.ToLower().Contains(query) || (p.Description != null && p.Description.ToLower().Contains(query)))
                .ToListAsync();

            foreach (var p in projects)
            {
                if (isAdmin || p.OwnerId == userId || p.TeamLeadId == userId || p.CreatorId == userId || p.TeamMembers.Any(u => u.Id == userId) || p.FollowUpMembers.Any(u => u.Id == userId) || p.ExecutiveMembers.Any(u => u.Id == userId))
                {
                    vm.Results.Add(new GlobalSearchResult
                    {
                        Type = "Project",
                        Title = p.Name,
                        Description = p.Description ?? "No description",
                        Status = p.Status ?? "",
                        Url = Url.Action("Details", "Projects", new { id = p.Id }) ?? "",
                        Icon = "bi-briefcase"
                    });
                }
            }

            // 2. Tasks
            var tasks = await _context.ProjectTasks
                .Include(t => t.Project)
                .Include(t => t.Assignees)
                .Include(t => t.FollowUpMembers)
                .Include(t => t.ExecutiveMembers)
                .Where(t => t.Title.ToLower().Contains(query) || (t.Description != null && t.Description.ToLower().Contains(query)))
                .ToListAsync();

            foreach (var t in tasks)
            {
                bool hasAccess = isAdmin || t.CreatedById == userId || t.AssigneeId == userId || t.Assignees.Any(a => a.Id == userId) || t.FollowUpMembers.Any(u => u.Id == userId) || t.ExecutiveMembers.Any(u => u.Id == userId);
                if (!hasAccess && t.Project != null)
                {
                    hasAccess = t.Project.OwnerId == userId || t.Project.TeamLeadId == userId || t.Project.CreatorId == userId;
                }
                
                if (hasAccess)
                {
                    vm.Results.Add(new GlobalSearchResult
                    {
                        Type = "Task",
                        Title = t.Title,
                        Description = t.Description ?? "No description",
                        Status = t.Status ?? "",
                        Url = Url.Action("Details", "Tasks", new { id = t.Id }) ?? "",
                        Icon = "bi-list-check"
                    });
                }
            }

            // 3. Tickets
            var tickets = await _context.Tickets
                .Where(t => t.Subject.ToLower().Contains(query) || (t.Description != null && t.Description.ToLower().Contains(query)))
                .ToListAsync();

            foreach (var t in tickets)
            {
                if (isAdmin || t.RequesterId == userId || t.AssignedId == userId)
                {
                    vm.Results.Add(new GlobalSearchResult
                    {
                        Type = "Ticket",
                        Title = $"Ticket #{t.Id}: {t.Subject}",
                        Description = t.Description ?? "No description",
                        Status = "", // Requires join with Status
                        Url = Url.Action("Details", "Tickets", new { id = t.Id }) ?? "",
                        Icon = "bi-ticket"
                    });
                }
            }

            // 4. Users
            var users = await _context.Users
                .Where(u => u.Name.ToLower().Contains(query) || u.Email.ToLower().Contains(query) || (u.Department != null && u.Department.ToLower().Contains(query)))
                .ToListAsync();

            foreach (var u in users)
            {
                vm.Results.Add(new GlobalSearchResult
                {
                    Type = "User",
                    Title = u.Name,
                    Description = $"{u.Email} - {u.Department ?? "No Department"}",
                    Status = u.IsActive ? "Active" : "Inactive",
                    Url = Url.Action("Details", "UsersManager", new { id = u.Id }) ?? "",
                    Icon = "bi-person"
                });
            }

            // 5. Assets
            var assets = await _context.Assets
                .Where(a => a.Name.ToLower().Contains(query) || (a.Tag != null && a.Tag.ToLower().Contains(query)) || (a.SerialNumber != null && a.SerialNumber.ToLower().Contains(query)))
                .ToListAsync();

            foreach (var a in assets)
            {
                if (isAdmin || a.UserId == userId)
                {
                    vm.Results.Add(new GlobalSearchResult
                    {
                        Type = "Asset",
                        Title = $"{a.Tag}: {a.Name}",
                        Description = $"S/N: {a.SerialNumber ?? "N/A"}",
                        Status = a.Status ?? "",
                        Url = Url.Action("Details", "Assets", new { id = a.Id }) ?? "",
                        Icon = "bi-pc-display"
                    });
                }
            }

            // 6. Solutions (KB)
            var solutions = await _context.Solutions
                .Where(s => s.Title.ToLower().Contains(query) || (s.Content != null && s.Content.ToLower().Contains(query)))
                .ToListAsync();

            foreach (var s in solutions)
            {
                if (isAdmin || s.Status == "Published" || s.CreatedBy == userId || s.OwnerId == userId)
                {
                    vm.Results.Add(new GlobalSearchResult
                    {
                        Type = "Solution",
                        Title = s.Title,
                        Description = "Knowledge Base Article",
                        Status = s.Status,
                        Url = Url.Action("Details", "Solutions", new { id = s.Id }) ?? "",
                        Icon = "bi-journal-text"
                    });
                }
            }

            // 7. Contracts
            var contracts = await _context.Contracts
                .Where(c => c.Name.ToLower().Contains(query) || (c.Number != null && c.Number.ToLower().Contains(query)))
                .ToListAsync();

            foreach (var c in contracts)
            {
                if (isAdmin || c.CreatedById == userId || c.AssignedToId == userId)
                {
                    vm.Results.Add(new GlobalSearchResult
                    {
                        Type = "Contract",
                        Title = $"{c.Number}: {c.Name}",
                        Description = $"Vendor ID: {c.VendorId}",
                        Status = c.Status ?? "Draft",
                        Url = Url.Action("Details", "Contracts", new { id = c.Id }) ?? "",
                        Icon = "bi-file-earmark-ruled"
                    });
                }
            }

            return View(vm);
        }
    }
}
