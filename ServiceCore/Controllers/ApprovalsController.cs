using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;
using System.Security.Claims;using ServiceCore.Services;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class ApprovalsController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly IEmailService _emailService;

        public ApprovalsController(ServiceCoreDbContext db, IEmailService emailService)
        {
            _db = db;
            _emailService = emailService;
        }

        public async Task<IActionResult> Index()
        {
            var role = User.FindFirstValue(ClaimTypes.Role);
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

            var query = _db.Approvals
                .Include(a => a.Requester)
                .Include(a => a.Approver)
                .AsQueryable();

            // If not admin/agent, only show things assigned to them or requested by them
            if (role != "Admin" && role != "Agent")
            {
                query = query.Where(a => a.RequesterId == userId || a.ApproverId == userId);
            }

            var items = await query.OrderByDescending(a => a.CreatedAt).ToListAsync();
            return View(items);
        }

        [HttpPost]
        public async Task<IActionResult> Action(int id, string status, string comments)
        {
            var approval = await _db.Approvals.FindAsync(id);
            if (approval == null) return NotFound();

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

            approval.Status = status;
            approval.Comments = comments;
            approval.ActedAt = ServiceCore.Helpers.CairoTime.Now;
            approval.ApproverId = userId;

            // Handle Specific Side Effects
            if (approval.RequestType == "Ticket_Resolution" && approval.RelatedId.HasValue)
            {
                var ticket = await _db.Tickets.FindAsync(approval.RelatedId.Value);
                if (ticket != null)
                {
                    if (status == "Approved")
                    {
                        var closedStatus = await _db.TicketStatuses.FirstOrDefaultAsync(s => s.Name == "Closed");
                        if (closedStatus != null)
                        {
                            ticket.StatusId = closedStatus.Id;
                            ticket.ResolutionDate = ServiceCore.Helpers.CairoTime.Now;
                        }
                    }

                    // Add a concise comment to the ticket
                    var commentContent = string.IsNullOrWhiteSpace(comments) ? status : $"{status} - {comments}";
                    var newComment = new TicketComment
                    {
                        TicketId = ticket.Id,
                        UserId = userId,
                        Content = commentContent,
                        CreatedAt = ServiceCore.Helpers.CairoTime.Now
                    };
                    _db.TicketComments.Add(newComment);
                }
            }

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> RequestApproval(string type, int relatedId, string subject, string description)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            var requester = await _db.Users.Include(u => u.ApprovalManager).FirstOrDefaultAsync(u => u.Id == userId);

            var request = new Approval
            {
                RequestType = type,
                RelatedId = relatedId,
                Subject = subject,
                Description = description,
                RequesterId = userId,
                ApproverId = requester?.ApprovalManagerId,
                Status = "Pending"
            };

            _db.Approvals.Add(request);
            await _db.SaveChangesAsync();

            // Send Email Notification
            if (requester?.ApprovalManager != null && !string.IsNullOrEmpty(requester.ApprovalManager.Email))
            {
                var emailBody = $"Hello {requester.ApprovalManager.Name},\n\n" +
                                $"User {requester.Name} has requested your approval.\n\n" +
                                $"Subject: {subject}\n" +
                                $"Description: {description}\n\n" +
                                "Please login to HelporaDesk to review and respond to this request.\n\n" +
                                "Thanks,\nSG Group Support";
                try
                {
                    await _emailService.SendEmailAsync(requester.ApprovalManager.Email, $"Action Required: Approval Request - {subject}", emailBody);
                }
                catch (Exception) { /* Ignore email errors to prevent workflow disruption */ }
            }

            TempData["Success"] = "Approval request submitted.";
            return RedirectToAction("Details", "Tickets", new { id = relatedId });
        }
    }
}

