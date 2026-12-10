using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Constants;
using ServiceCore.Data;
using ServiceCore.Models;
using ServiceCore.Services;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class VacanciesController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly VacanciesDbContext _vacDb;
        private readonly ISharedFileStorage _fileStorage;
        private readonly IEmailService _emailService;
        private readonly IPermissionService _permissionService;

        public VacanciesController(
            ServiceCoreDbContext db,
            VacanciesDbContext vacDb,
            ISharedFileStorage fileStorage,
            IEmailService emailService,
            IPermissionService permissionService)
        {
            _db = db;
            _vacDb = vacDb;
            _fileStorage = fileStorage;
            _emailService = emailService;
            _permissionService = permissionService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            int? vacancyId,
            int? minAge,
            int? maxAge,
            string? appStatus,
            string? vacancyStatus)
        {
            var vacanciesQuery = _vacDb.OpenVacancies
                .Include(v => v.Applications)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(vacancyStatus))
            {
                vacanciesQuery = vacanciesQuery.Where(v => v.Status == vacancyStatus);
            }

            var vacancies = await vacanciesQuery
                .OrderByDescending(v => v.CreatedAt)
                .ToListAsync();

            var appsQuery = _vacDb.VacancyApplications
                .Include(a => a.OpenVacancy)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                appsQuery = appsQuery.Where(a =>
                    a.ApplicantName.Contains(term) ||
                    a.PhoneNumber.Contains(term) ||
                    (a.Email != null && a.Email.Contains(term)) ||
                    (a.OpenVacancy != null && a.OpenVacancy.JobTitle.Contains(term)));
            }

            if (vacancyId.HasValue && vacancyId.Value > 0)
            {
                int vId = vacancyId.Value;
                appsQuery = appsQuery.Where(a => a.OpenVacancyId == vId);
            }

            if (minAge.HasValue)
            {
                appsQuery = appsQuery.Where(a => a.Age.HasValue && a.Age.Value >= minAge.Value);
            }

            if (maxAge.HasValue)
            {
                appsQuery = appsQuery.Where(a => a.Age.HasValue && a.Age.Value <= maxAge.Value);
            }

            if (!string.IsNullOrWhiteSpace(appStatus))
            {
                appsQuery = appsQuery.Where(a => a.Status == appStatus);
            }

            var applications = await appsQuery
                .OrderByDescending(a => a.SubmittedAt)
                .ToListAsync();

            bool isAdmin = User.IsInRole("Admin");
            ViewBag.CanCreate = isAdmin || await _permissionService.HasPermissionAsync(User, Permissions.Vacancies_Create);
            ViewBag.CanEdit = isAdmin || await _permissionService.HasPermissionAsync(User, Permissions.Vacancies_Edit);
            ViewBag.CanDelete = isAdmin || await _permissionService.HasPermissionAsync(User, Permissions.Vacancies_Delete);

            ViewBag.AllVacancies = await _vacDb.OpenVacancies.AsNoTracking().OrderBy(v => v.JobTitle).ToListAsync();
            ViewBag.Departments = await _db.Departments.AsNoTracking().OrderBy(d => d.Name).Select(d => d.Name).ToListAsync();
            ViewBag.Locations = await _db.Locations.AsNoTracking().OrderBy(l => l.Name).ToListAsync();
            ViewBag.Applications = applications;

            ViewBag.Search = search;
            ViewBag.VacancyId = vacancyId;
            ViewBag.MinAge = minAge;
            ViewBag.MaxAge = maxAge;
            ViewBag.AppStatus = appStatus;
            ViewBag.VacancyStatus = vacancyStatus;

            return View(vacancies);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            string jobTitle,
            string? department,
            int? locationId,
            string responsibilities,
            string requirements,
            string? notificationEmail,
            string status = "Open")
        {
            if (string.IsNullOrWhiteSpace(jobTitle) || string.IsNullOrWhiteSpace(responsibilities) || string.IsNullOrWhiteSpace(requirements))
            {
                TempData["Error"] = "Job Title, Responsibilities, and Requirements are required.";
                return RedirectToAction(nameof(Index));
            }

            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int.TryParse(userIdStr, out int userId);

            string? locationName = null;
            if (locationId.HasValue && locationId.Value > 0)
            {
                locationName = await _db.Locations
                    .Where(l => l.Id == locationId.Value)
                    .Select(l => l.Name)
                    .FirstOrDefaultAsync();
            }

            var vacancy = new OpenVacancy
            {
                JobTitle = jobTitle.Trim(),
                Department = string.IsNullOrWhiteSpace(department) ? null : department.Trim(),
                LocationId = locationId.HasValue && locationId.Value > 0 ? locationId : null,
                LocationName = locationName,
                Responsibilities = responsibilities.Trim(),
                Requirements = requirements.Trim(),
                NotificationEmail = string.IsNullOrWhiteSpace(notificationEmail) ? null : notificationEmail.Trim(),
                Status = string.IsNullOrWhiteSpace(status) ? "Open" : status.Trim(),
                CreatedById = userId != 0 ? userId : null,
                CreatedAt = ServiceCore.Helpers.CairoTime.Now
            };

            _vacDb.OpenVacancies.Add(vacancy);
            await _vacDb.SaveChangesAsync();

            TempData["Success"] = $"Vacancy '{vacancy.JobTitle}' created and synced to Careers DB.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            string jobTitle,
            string? department,
            int? locationId,
            string responsibilities,
            string requirements,
            string? notificationEmail,
            string status = "Open")
        {
            var vacancy = await _vacDb.OpenVacancies.FindAsync(id);
            if (vacancy == null) return NotFound();

            if (string.IsNullOrWhiteSpace(jobTitle) || string.IsNullOrWhiteSpace(responsibilities) || string.IsNullOrWhiteSpace(requirements))
            {
                TempData["Error"] = "Job Title, Responsibilities, and Requirements are required.";
                return RedirectToAction(nameof(Index));
            }

            string? locationName = null;
            if (locationId.HasValue && locationId.Value > 0)
            {
                locationName = await _db.Locations
                    .Where(l => l.Id == locationId.Value)
                    .Select(l => l.Name)
                    .FirstOrDefaultAsync();
            }

            vacancy.JobTitle = jobTitle.Trim();
            vacancy.Department = string.IsNullOrWhiteSpace(department) ? null : department.Trim();
            vacancy.LocationId = locationId.HasValue && locationId.Value > 0 ? locationId : null;
            vacancy.LocationName = locationName;
            vacancy.Responsibilities = responsibilities.Trim();
            vacancy.Requirements = requirements.Trim();
            vacancy.NotificationEmail = string.IsNullOrWhiteSpace(notificationEmail) ? null : notificationEmail.Trim();
            vacancy.Status = string.IsNullOrWhiteSpace(status) ? "Open" : status.Trim();
            vacancy.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;

            await _vacDb.SaveChangesAsync();
            TempData["Success"] = $"Vacancy '{vacancy.JobTitle}' updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var vacancy = await _vacDb.OpenVacancies
                .Include(v => v.Applications)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vacancy == null) return NotFound();

            foreach (var app in vacancy.Applications)
            {
                if (!string.IsNullOrEmpty(app.CvFilePath))
                {
                    _fileStorage.DeleteFile(app.CvFilePath);
                }
            }

            _vacDb.OpenVacancies.Remove(vacancy);
            await _vacDb.SaveChangesAsync();
            TempData["Success"] = $"Vacancy '{vacancy.JobTitle}' deleted.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddApplication(
            int openVacancyId,
            string applicantName,
            int? age,
            string phoneNumber,
            string? email,
            string? notes,
            IFormFile? cvFile)
        {
            return await SaveApplicationInternal(openVacancyId, applicantName, age, phoneNumber, email, notes, cvFile, redirectToPublic: false);
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Apply(int? id)
        {
            var openVacancies = await _vacDb.OpenVacancies
                .AsNoTracking()
                .Where(v => v.Status == "Open")
                .OrderByDescending(v => v.CreatedAt)
                .ToListAsync();

            ViewBag.SelectedVacancyId = id;
            return View(openVacancies);
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitApplication(
            int openVacancyId,
            string applicantName,
            int? age,
            string phoneNumber,
            string? email,
            string? notes,
            IFormFile? cvFile)
        {
            return await SaveApplicationInternal(openVacancyId, applicantName, age, phoneNumber, email, notes, cvFile, redirectToPublic: true);
        }

        private async Task<IActionResult> SaveApplicationInternal(
            int openVacancyId,
            string applicantName,
            int? age,
            string phoneNumber,
            string? email,
            string? notes,
            IFormFile? cvFile,
            bool redirectToPublic)
        {
            var vacancy = await _vacDb.OpenVacancies.FirstOrDefaultAsync(v => v.Id == openVacancyId);
            if (vacancy == null)
            {
                TempData["Error"] = "Selected job vacancy was not found.";
                return redirectToPublic ? RedirectToAction(nameof(Apply)) : RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(applicantName) || string.IsNullOrWhiteSpace(phoneNumber))
            {
                TempData["Error"] = "Applicant Name and Phone Number are required.";
                return redirectToPublic ? RedirectToAction(nameof(Apply), new { id = openVacancyId }) : RedirectToAction(nameof(Index));
            }

            string? cvName = null;
            string? cvPath = null;
            long? cvSize = null;
            byte[]? cvBytes = null;

            if (cvFile != null && cvFile.Length > 0)
            {
                cvName = Path.GetFileName(cvFile.FileName);
                using (var ms = new MemoryStream())
                {
                    await cvFile.CopyToAsync(ms);
                    cvBytes = ms.ToArray();
                }
                cvSize = cvFile.Length;
                cvPath = $"db://cv/{Guid.NewGuid()}{Path.GetExtension(cvName)}";
            }

            var app = new VacancyApplication
            {
                OpenVacancyId = vacancy.Id,
                ApplicantName = applicantName.Trim(),
                Age = age,
                PhoneNumber = phoneNumber.Trim(),
                Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
                CvFileName = cvName,
                CvFilePath = cvPath,
                CvFileSize = cvSize,
                CvData = cvBytes,
                Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
                Status = "New",
                SubmittedAt = ServiceCore.Helpers.CairoTime.Now
            };

            _vacDb.VacancyApplications.Add(app);
            await _vacDb.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(vacancy.NotificationEmail))
            {
                try
                {
                    var body = $@"
<h3>New Job Application Received</h3>
<p><strong>Job Title:</strong> {System.Net.WebUtility.HtmlEncode(vacancy.JobTitle)}</p>
<p><strong>Applicant Name:</strong> {System.Net.WebUtility.HtmlEncode(app.ApplicantName)}</p>
<p><strong>Age:</strong> {(app.Age.HasValue ? app.Age.Value.ToString() : "N/A")}</p>
<p><strong>Phone Number:</strong> {System.Net.WebUtility.HtmlEncode(app.PhoneNumber)}</p>
<p><strong>Email:</strong> {System.Net.WebUtility.HtmlEncode(app.Email ?? "N/A")}</p>
<p><strong>CV:</strong> {System.Net.WebUtility.HtmlEncode(cvName ?? "Not attached")}</p>
<p><strong>Submitted At:</strong> {app.SubmittedAt:yyyy-MM-dd HH:mm}</p>";
                    await _emailService.SendEmailAsync(
                        vacancy.NotificationEmail,
                        $"New Application: {vacancy.JobTitle} - {app.ApplicantName}",
                        body);
                }
                catch { }
            }

            TempData["Success"] = redirectToPublic
                ? $"Thank you, {app.ApplicantName}! Your application for '{vacancy.JobTitle}' has been submitted."
                : $"Candidate '{app.ApplicantName}' added for '{vacancy.JobTitle}'.";

            return redirectToPublic ? RedirectToAction(nameof(Apply), new { id = openVacancyId }) : RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> DownloadCv(int id)
        {
            var app = await _vacDb.VacancyApplications.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
            if (app == null) return NotFound("Application not found.");

            var ext = Path.GetExtension(app.CvFileName ?? ".pdf").ToLowerInvariant();
            var contentType = ext switch
            {
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                _ => "application/octet-stream"
            };

            if (app.CvData != null && app.CvData.Length > 0)
            {
                return File(app.CvData, contentType, app.CvFileName ?? $"cv-{id}{ext}");
            }

            if (string.IsNullOrEmpty(app.CvFilePath))
                return NotFound("CV file not found.");

            var physicalPath = _fileStorage.ResolvePhysicalPath(app.CvFilePath);
            if (string.IsNullOrEmpty(physicalPath) || !System.IO.File.Exists(physicalPath))
                return NotFound($"CV file missing: {app.CvFileName}");

            return PhysicalFile(physicalPath, contentType, app.CvFileName ?? $"cv-{id}{ext}");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateApplicationStatus(int id, string status)
        {
            var app = await _vacDb.VacancyApplications.FindAsync(id);
            if (app == null) return NotFound();

            if (!string.IsNullOrWhiteSpace(status))
            {
                app.Status = status.Trim();
                await _vacDb.SaveChangesAsync();
                TempData["Success"] = $"Application status updated to '{app.Status}'.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteApplication(int id)
        {
            var app = await _vacDb.VacancyApplications.FindAsync(id);
            if (app == null) return NotFound();

            if (!string.IsNullOrEmpty(app.CvFilePath) && !app.CvFilePath.StartsWith("db://"))
            {
                _fileStorage.DeleteFile(app.CvFilePath);
            }

            _vacDb.VacancyApplications.Remove(app);
            await _vacDb.SaveChangesAsync();
            TempData["Success"] = $"Application from '{app.ApplicantName}' deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}
