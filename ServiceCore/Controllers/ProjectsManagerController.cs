using System.Linq;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using ServiceCore.Data;
using ServiceCore.Models;

namespace ServiceCore.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ProjectsManagerController : Controller
    {
        private readonly ServiceCoreDbContext _db;

        public ProjectsManagerController(ServiceCoreDbContext db)
        {
            _db = db;
        }

        public IActionResult Index()
        {
            var projects = _db.Projects
                .Include(p => p.Owner)
                .ToList();
            return View(projects);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.Users = _db.Users.ToList();
            return View();
        }

        [HttpPost]
        public IActionResult Create(Project project)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Users = _db.Users.ToList();
                return View(project);
            }
            _db.Projects.Add(project);
            _db.SaveChanges();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var project = _db.Projects.FirstOrDefault(p => p.Id == id);
            if (project == null) return NotFound();
            ViewBag.Users = _db.Users.ToList();
            return View(project);
        }

        [HttpPost]
        public IActionResult Edit(Project project)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Users = _db.Users.ToList();
                return View(project);
            }
            _db.Projects.Update(project);
            _db.SaveChanges();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            var project = _db.Projects
                .Include(p => p.TeamMembers)
                .Include(p => p.Tasks)
                .Include(p => p.Milestones)
                .FirstOrDefault(p => p.Id == id);

            if (project == null) return NotFound();

            var projectId = project.Id;

            // 1. Clear ActivityLogs referencing this project (nullify ProjectId but preserve the log entry)
            var activityLogs = _db.ActivityLogs.Where(al => al.ProjectId == projectId).ToList();
            foreach (var log in activityLogs)
            {
                log.ProjectId = null;
            }

            // 2. Fetch and delete related Comments and Attachments for all tasks under this project
            var taskIds = project.Tasks.Select(t => t.Id).ToList();
            if (taskIds.Any())
            {
                var comments = _db.Comments.Where(c => taskIds.Contains(c.ProjectTaskId)).ToList();
                _db.Comments.RemoveRange(comments);

                var attachments = _db.Attachments.Where(a => taskIds.Contains(a.ProjectTaskId)).ToList();
                _db.Attachments.RemoveRange(attachments);

                // Clear task assignees (many-to-many join entries)
                foreach (var task in project.Tasks)
                {
                    task.Assignees.Clear();
                }

                // Delete the tasks
                _db.ProjectTasks.RemoveRange(project.Tasks);
            }

            // 3. Delete Milestones
            if (project.Milestones.Any())
            {
                _db.Milestones.RemoveRange(project.Milestones);
            }

            // 4. Clear project team members (many-to-many join entries)
            project.TeamMembers.Clear();

            // 5. Remove the project
            _db.Projects.Remove(project);
            _db.SaveChanges();
            return RedirectToAction(nameof(Index));
        }
    }
}
