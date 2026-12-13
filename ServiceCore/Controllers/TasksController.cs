using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using ServiceCore.Helpers;
using ServiceCore.Models;
using Microsoft.CSharp.RuntimeBinder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ServiceCore.Data;
using ServiceCore.Helpers;
using ServiceCore.Models;
using ServiceCore.Services;

namespace ServiceCore.Controllers;

[Authorize]
public class TasksController : Controller
{
	[CompilerGenerated]
	private static class _003C_003Eo__13
	{
		public static CallSite<Func<CallSite, object, bool, object>> _003C_003Ep__0;

		public static CallSite<Func<CallSite, object, bool, object>> _003C_003Ep__1;

		public static CallSite<Func<CallSite, object, bool, object>> _003C_003Ep__2;

		public static CallSite<Func<CallSite, object, bool, object>> _003C_003Ep__3;

		public static CallSite<Func<CallSite, object, bool, object>> _003C_003Ep__4;

		public static CallSite<Func<CallSite, object, bool, object>> _003C_003Ep__5;

		public static CallSite<Func<CallSite, object, bool, object>> _003C_003Ep__6;

		public static CallSite<Func<CallSite, object, bool, object>> _003C_003Ep__7;

		public static CallSite<Func<CallSite, object, bool, object>> _003C_003Ep__8;
	}

	private readonly ServiceCoreDbContext _context;

	private readonly IEmailService _emailService;

	private readonly IPermissionService _permissionService;

	private readonly IUserSelectionService _userSelectionService;

	private readonly IAuditLogService _auditLogService;

	private readonly TaskFileStorage _taskFileStorage;

	private readonly IWebHostEnvironment _env;

	private readonly IConfiguration _configuration;

	private readonly IAccessScopeService _accessScopeService;

	public TasksController(ServiceCoreDbContext context, IEmailService emailService, IPermissionService permissionService, IUserSelectionService userSelectionService, IAuditLogService auditLogService, TaskFileStorage taskFileStorage, IWebHostEnvironment env, IConfiguration configuration, IAccessScopeService accessScopeService)
	{
		_context = context;
		_emailService = emailService;
		_permissionService = permissionService;
		_userSelectionService = userSelectionService;
		_auditLogService = auditLogService;
		_taskFileStorage = taskFileStorage;
		_env = env;
		_configuration = configuration;
		_accessScopeService = accessScopeService;
	}

	private bool UserHasAccess(ProjectTask task)
	{
		int userId = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
		if (base.User.IsInRole("Admin") || base.User.IsInRole("Agent") || base.User.IsInRole("Technical") || base.User.IsInRole("Team Leader"))
		{
			return true;
		}
		if (base.User.IsInRole("User"))
		{
			return task.AssigneeId == userId || (task.Assignees != null && task.Assignees.Any((User a) => a.Id == userId));
		}
		if (task.CreatedById == userId)
		{
			return true;
		}
		if (task.Project != null)
		{
			if (task.Project.OwnerId == userId)
			{
				return true;
			}
			if (task.Project.TeamLeadId == userId)
			{
				return true;
			}
			if (task.Project.TeamMembers != null && task.Project.TeamMembers.Any((User tm) => tm.Id == userId))
			{
				return true;
			}
			if (task.Project.FollowUpMembers != null && task.Project.FollowUpMembers.Any((User tm) => tm.Id == userId))
			{
				return true;
			}
			if (task.Project.ExecutiveMembers != null && task.Project.ExecutiveMembers.Any((User tm) => tm.Id == userId))
			{
				return true;
			}
		}
		if (task.AssigneeId == userId)
		{
			return true;
		}
		if (task.Assignees != null && task.Assignees.Any((User a) => a.Id == userId))
		{
			return true;
		}
		if (task.FollowUpMembers != null && task.FollowUpMembers.Any((User fm) => fm.Id == userId))
		{
			return true;
		}
		if (task.ExecutiveMembers != null && task.ExecutiveMembers.Any((User em) => em.Id == userId))
		{
			return true;
		}
		return false;
	}

	private bool IsTaskCreator(ProjectTask task)
	{
		int num = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
		return task.CreatedById == num;
	}

	private Task AuditTaskAsync(string action, ProjectTask task, object? oldValue = null, object? newValue = null)
	{
		return _auditLogService.LogAsync(base.User, base.HttpContext, action, "Task", task.Id.ToString(), oldValue, newValue);
	}

	private static readonly HashSet<string> AllowedNotificationRoles = new(StringComparer.OrdinalIgnoreCase)
	{
		"Marketing Specialist",
		"Creative Art Director",
		"Deputy operation",
		"Deputy Operation",
		"Team Leader",
		"Admin",
		"Administrator",
		"System Admin"
	};

	private bool IsAllowedNotificationRole(User user)
	{
		if (user == null || string.IsNullOrWhiteSpace(user.Role)) return false;
		return AllowedNotificationRoles.Contains(user.Role.Trim());
	}

	private List<User> GetTargetNotificationRecipients(ProjectTask task, bool includeCreator = true)
	{
		var candidates = new List<User>();

		if (includeCreator && task.Creator != null)
		{
			candidates.Add(task.Creator);
		}

		if (task.Assignees != null) candidates.AddRange(task.Assignees);
		if (task.FollowUpMembers != null) candidates.AddRange(task.FollowUpMembers);
		if (task.ExecutiveMembers != null) candidates.AddRange(task.ExecutiveMembers);

		var assigneeIds = task.Assignees != null ? task.Assignees.Select(a => a.Id).ToHashSet() : new HashSet<int>();
		if (task.AssigneeId.HasValue) assigneeIds.Add(task.AssigneeId.Value);

		int creatorId = task.CreatedById ?? 0;

		return candidates
			.Where(u => u != null && !string.IsNullOrWhiteSpace(u.Email))
			.Where(u => assigneeIds.Contains(u.Id) || (includeCreator && u.Id == creatorId) || IsAllowedNotificationRole(u))
			.GroupBy(u => u.Email.Trim().ToLowerInvariant())
			.Select(g => g.First())
			.ToList();
	}

	private List<User> GetAllTeamMembersForCommentNotification(ProjectTask task)
	{
		var candidates = new List<User>();

		if (task.Creator != null) candidates.Add(task.Creator);
		if (task.Assignee != null) candidates.Add(task.Assignee);
		if (task.Assignees != null) candidates.AddRange(task.Assignees);
		if (task.FollowUpMembers != null) candidates.AddRange(task.FollowUpMembers);
		if (task.ExecutiveMembers != null) candidates.AddRange(task.ExecutiveMembers);

		return candidates
			.Where(u => u != null && !string.IsNullOrWhiteSpace(u.Email))
			.GroupBy(u => u.Email.Trim().ToLowerInvariant())
			.Select(g => g.First())
			.ToList();
	}

	private class TaskFilterSessionState
	{
		public string? StatusFilter { get; set; }
		public string? PriorityFilter { get; set; }
		public DateTime? StartDate { get; set; }
		public DateTime? EndDate { get; set; }
		public bool? Unassigned { get; set; }
		public int? AssigneeId { get; set; }
		public bool? AssignedToMe { get; set; }
		public string? SortBy { get; set; }
	}

	public async Task<IActionResult> Index(
		int? projectId,
		string? statusFilter,
		string? priorityFilter,
		DateTime? startDate,
		DateTime? endDate,
		bool? unassigned,
		int? assigneeId,
		string? sortBy,
		bool? assignedToMe = null,
		bool? reset = false,
		int page = 1,
		int pageSize = 20)
	{
		string sessionKey = $"TaskFilters_{projectId ?? 0}";

		if (reset == true)
		{
			HttpContext.Session.Remove(sessionKey);
			return RedirectToAction(nameof(Index), new { projectId });
		}

		bool hasFilterInQuery = Request.Query.ContainsKey("statusFilter") ||
		                        Request.Query.ContainsKey("priorityFilter") ||
		                        Request.Query.ContainsKey("startDate") ||
		                        Request.Query.ContainsKey("endDate") ||
		                        Request.Query.ContainsKey("unassigned") ||
		                        Request.Query.ContainsKey("assigneeId") ||
		                        Request.Query.ContainsKey("assignedToMe") ||
		                        Request.Query.ContainsKey("sortBy");

		if (hasFilterInQuery)
		{
			// Save active filters into session
			var state = new TaskFilterSessionState
			{
				StatusFilter = statusFilter,
				PriorityFilter = priorityFilter,
				StartDate = startDate,
				EndDate = endDate,
				Unassigned = unassigned,
				AssigneeId = assigneeId,
				AssignedToMe = assignedToMe,
				SortBy = sortBy
			};
			HttpContext.Session.SetString(sessionKey, System.Text.Json.JsonSerializer.Serialize(state));
		}
		else
		{
			// Restore saved filters from session if available
			var savedJson = HttpContext.Session.GetString(sessionKey);
			if (!string.IsNullOrEmpty(savedJson))
			{
				try
				{
					var savedState = System.Text.Json.JsonSerializer.Deserialize<TaskFilterSessionState>(savedJson);
					if (savedState != null)
					{
						statusFilter = savedState.StatusFilter;
						priorityFilter = savedState.PriorityFilter;
						startDate = savedState.StartDate;
						endDate = savedState.EndDate;
						unassigned = savedState.Unassigned;
						assigneeId = savedState.AssigneeId;
						assignedToMe = savedState.AssignedToMe;
						sortBy = savedState.SortBy;
					}
				}
				catch { }
			}
		}

		int userId = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
		string role = base.User.FindFirstValue("http://schemas.microsoft.com/ws/2008/06/identity/claims/role") ?? string.Empty;
		int? userLocationId = null;
		int? @int = base.HttpContext.GetActiveLocationId();
		if (@int.HasValue && @int.Value != -1 && (role == "Admin" || role == "Agent" || role == "Technical" || role == "Team Leader"))
		{
			userLocationId = @int.Value;
		}

		IQueryable<ProjectTask> tasksQuery = _context.ProjectTasks
			.AsNoTracking()
			.AsSplitQuery()
			.Include((ProjectTask t) => t.Project).ThenInclude((Project p) => p.TeamMembers)
			.Include((ProjectTask t) => t.Project).ThenInclude((Project p) => p.FollowUpMembers)
			.Include((ProjectTask t) => t.Project).ThenInclude((Project p) => p.ExecutiveMembers)
			.Include((ProjectTask t) => t.Assignees)
			.Include((ProjectTask t) => t.FollowUpMembers)
			.Include((ProjectTask t) => t.ExecutiveMembers)
			.Include((ProjectTask t) => t.Assignee)
			.Include((ProjectTask t) => t.Milestone)
			.AsQueryable();

		if (projectId.HasValue)
		{
			int pId = projectId.Value;
			tasksQuery = tasksQuery.Where((ProjectTask t) => t.ProjectId == pId);
			base.ViewData["ProjectId"] = pId;
		}

		if (!string.IsNullOrWhiteSpace(statusFilter))
		{
			if (statusFilter == "Active")
			{
				tasksQuery = tasksQuery.Where((ProjectTask t) => t.Status == "Not Started" || t.Status == "To Do" || t.Status == "In Progress" || t.Status == "On Hold");
			}
			// "Not Started" and "To Do" are treated as the same status
			else if (statusFilter == "Not Started" || statusFilter == "To Do")
			{
				tasksQuery = tasksQuery.Where((ProjectTask t) => t.Status == "Not Started" || t.Status == "To Do");
			}
			else
			{
				tasksQuery = tasksQuery.Where((ProjectTask t) => t.Status == statusFilter);
			}
		}

		if (!string.IsNullOrWhiteSpace(priorityFilter))
		{
			tasksQuery = tasksQuery.Where((ProjectTask t) => t.Priority == priorityFilter);
		}

		if (startDate.HasValue)
		{
			tasksQuery = tasksQuery.Where(t => t.DueDate >= startDate.Value || t.CreatedAt >= startDate.Value);
		}

		if (endDate.HasValue)
		{
			var endOfDay = endDate.Value.Date.AddDays(1).AddTicks(-1);
			tasksQuery = tasksQuery.Where(t => t.DueDate <= endOfDay || t.CreatedAt <= endOfDay);
		}

		if (assignedToMe == true)
		{
			tasksQuery = tasksQuery.Where(t => t.AssigneeId == (int?)userId || t.Assignees.Any(a => a.Id == userId));
		}

		if (unassigned == true)
		{
			tasksQuery = tasksQuery.Where(t => t.AssigneeId == null && !t.Assignees.Any());
		}
		else if (assigneeId.HasValue && assigneeId.Value > 0)
		{
			int targetAssigneeId = assigneeId.Value;
			tasksQuery = tasksQuery.Where(t => t.AssigneeId == targetAssigneeId || t.Assignees.Any(a => a.Id == targetAssigneeId));
		}

		bool isSuperAdmin = role == "Admin";
		bool isViewOnlyAssigned = !isSuperAdmin && await _permissionService.HasPermissionAsync(base.User, "Tasks_ViewOnlyAssigned");

		if (role == "User")
		{
			tasksQuery = tasksQuery.Where((ProjectTask t) => t.AssigneeId == (int?)userId || t.Assignees.Any((User a) => a.Id == userId));
		}
		else if (isViewOnlyAssigned)
		{
			tasksQuery = tasksQuery.Where((ProjectTask t) =>
				t.CreatedById == (int?)userId ||
				t.AssigneeId == (int?)userId ||
				t.Assignees.Any((User a) => a.Id == userId) ||
				t.FollowUpMembers.Any((User fm) => fm.Id == userId) ||
				t.ExecutiveMembers.Any((User em) => em.Id == userId));
		}
		else
		{
			bool isElevatedRole = role == "Admin" || role == "Agent" || role == "Technical" || role == "Team Leader";
			if (!isSuperAdmin && userLocationId.HasValue && isElevatedRole)
			{
				tasksQuery = tasksQuery.Where((ProjectTask t) => t.Project.LocationId == userLocationId.Value);
			}
			if (!isElevatedRole)
			{
				tasksQuery = tasksQuery.Where((ProjectTask t) => t.CreatedById == (int?)userId || t.Project.OwnerId == (int?)userId || t.Project.TeamLeadId == (int?)userId || t.Project.TeamMembers.Any((User tm) => tm.Id == userId) || t.Project.FollowUpMembers.Any((User tm) => tm.Id == userId) || t.Project.ExecutiveMembers.Any((User tm) => tm.Id == userId) || t.Assignees.Any((User a) => a.Id == userId) || t.AssigneeId == (int?)userId || t.FollowUpMembers.Any((User fm) => fm.Id == userId) || t.ExecutiveMembers.Any((User em) => em.Id == userId));
			}
		}

		base.ViewData["StatusFilter"] = statusFilter;
		base.ViewData["PriorityFilter"] = priorityFilter;
		base.ViewData["StartDateFilter"] = startDate?.ToString("yyyy-MM-dd");
		base.ViewData["EndDateFilter"] = endDate?.ToString("yyyy-MM-dd");
		base.ViewData["UnassignedFilter"] = unassigned == true;
		base.ViewData["AssigneeFilter"] = assigneeId;
		base.ViewData["AssignedToMe"] = assignedToMe == true;
		base.ViewData["SortBy"] = sortBy;
		base.ViewData["AvailableUsers"] = await _context.Users.AsNoTracking().Where(u => u.IsActive).OrderBy(u => u.Name).ToListAsync();

		int totalCount = await tasksQuery.CountAsync();
		page = Math.Max(1, page);
		pageSize = Math.Clamp(pageSize, 5, 100);

		IQueryable<ProjectTask> orderedQuery;
		if (sortBy == "date_desc")
		{
			orderedQuery = tasksQuery.OrderByDescending(t => t.CreatedAt);
		}
		else if (sortBy == "date_asc")
		{
			orderedQuery = tasksQuery.OrderBy(t => t.CreatedAt);
		}
		else
		{
			orderedQuery = tasksQuery
				.OrderBy((ProjectTask t) => t.Status == "Done")
				.ThenBy((ProjectTask t) => t.Priority == "Critical" ? 0 : t.Priority == "High" ? 1 : t.Priority == "Medium" ? 2 : t.Priority == "Low" ? 3 : 4)
				.ThenBy((ProjectTask t) => t.DueDate ?? DateTime.MaxValue)
				.ThenByDescending((ProjectTask t) => t.CreatedAt);
		}

		var tasksList = await orderedQuery
			.Skip((page - 1) * pageSize)
			.Take(pageSize)
			.ToListAsync();

		int totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

		base.ViewData["PageNumber"] = page;
		base.ViewData["PageSize"] = pageSize;
		base.ViewData["TotalPages"] = totalPages;
		base.ViewData["TotalCount"] = totalCount;
		base.ViewData["HasPreviousPage"] = page > 1;
		base.ViewData["HasNextPage"] = page < totalPages;

		return View(tasksList);
	}

	public async Task<IActionResult> Details(int? id)
	{
		if (!id.HasValue)
		{
			return NotFound();
		}
		int taskId = id.Value;
		ProjectTask task = await _context.ProjectTasks.Include((ProjectTask t) => t.Project).ThenInclude((Project p) => p.TeamMembers).Include((ProjectTask t) => t.Project)
			.ThenInclude((Project p) => p.Tasks)
			.ThenInclude((ProjectTask pt) => pt.Assignees)
			.Include((ProjectTask t) => t.Assignee)
			.Include((ProjectTask t) => t.Assignees)
			.Include((ProjectTask t) => t.FollowUpMembers)
			.Include((ProjectTask t) => t.ExecutiveMembers)
			.Include((ProjectTask t) => t.Milestone)
			.Include((ProjectTask t) => t.Comments)
			.ThenInclude((Comment c) => c.User)
			.Include((ProjectTask t) => t.Attachments)
			.Include((ProjectTask t) => t.Creator)
			.FirstOrDefaultAsync((ProjectTask m) => m.Id == taskId);
		if (task == null)
		{
			return NotFound();
		}
		bool isBypass = !base.User.IsInRole("User") && (await _permissionService.HasPermissionAsync(base.User, "Tasks_Manage") || await _permissionService.HasPermissionAsync(base.User, "Tasks_View") || base.User.IsInRole("Admin"));
		if (!isBypass && !UserHasAccess(task))
		{
			return Forbid();
		}
		if (base.User.IsInRole("Admin"))
		{
			base.ViewBag.AdminAuditLogs = await _context.AuditLogs
				.AsNoTracking()
				.Where(al => al.EntityType == "Task" && al.EntityId == taskId.ToString())
				.OrderByDescending(al => al.CreatedAt)
				.ToListAsync();
		}
		int currentUserId2 = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
		bool isTaskFollowUp = task.FollowUpMembers.Any((User m) => m.Id == currentUserId2);
		bool isTaskExecutive = task.ExecutiveMembers.Any((User m) => m.Id == currentUserId2);
		bool isTaskAssignee = task.AssigneeId == currentUserId2 || task.Assignees.Any((User a) => a.Id == currentUserId2);
		if (_003C_003Eo__13._003C_003Ep__0 == null)
		{
			_003C_003Eo__13._003C_003Ep__0 = CallSite<Func<CallSite, object, bool, object>>.Create(Binder.SetMember(CSharpBinderFlags.None, "CanUploadAttachment", typeof(TasksController), new CSharpArgumentInfo[2]
			{
				CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null),
				CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.UseCompileTimeType, null)
			}));
		}
		Func<CallSite, object, bool, object> target = _003C_003Eo__13._003C_003Ep__0.Target;
		CallSite<Func<CallSite, object, bool, object>> _003C_003Ep__ = _003C_003Eo__13._003C_003Ep__0;
		object viewBag = base.ViewBag;
		bool flag = isBypass || isTaskFollowUp || isTaskExecutive;
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await _permissionService.HasPermissionAsync(base.User, "Tasks_UploadAttachment");
		}
		target(_003C_003Ep__, viewBag, flag2);
		if (_003C_003Eo__13._003C_003Ep__1 == null)
		{
			_003C_003Eo__13._003C_003Ep__1 = CallSite<Func<CallSite, object, bool, object>>.Create(Binder.SetMember(CSharpBinderFlags.None, "CanDownloadAttachment", typeof(TasksController), new CSharpArgumentInfo[2]
			{
				CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null),
				CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.UseCompileTimeType, null)
			}));
		}
		target = _003C_003Eo__13._003C_003Ep__1.Target;
		_003C_003Ep__ = _003C_003Eo__13._003C_003Ep__1;
		viewBag = base.ViewBag;
		bool flag3 = isBypass || UserHasAccess(task);
		bool flag4 = flag3;
		if (!flag4)
		{
			flag4 = await _permissionService.HasPermissionAsync(base.User, "Tasks_DownloadAttachment");
		}
		target(_003C_003Ep__, viewBag, flag4);
		if (_003C_003Eo__13._003C_003Ep__2 == null)
		{
			_003C_003Eo__13._003C_003Ep__2 = CallSite<Func<CallSite, object, bool, object>>.Create(Binder.SetMember(CSharpBinderFlags.None, "CanManageTask", typeof(TasksController), new CSharpArgumentInfo[2]
			{
				CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null),
				CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.UseCompileTimeType, null)
			}));
		}
		target = _003C_003Eo__13._003C_003Ep__2.Target;
		_003C_003Ep__ = _003C_003Eo__13._003C_003Ep__2;
		viewBag = base.ViewBag;
		target(_003C_003Ep__, viewBag, await _permissionService.HasPermissionAsync(base.User, "Tasks_Manage") || isBypass);
		bool canDeleteAny = await _permissionService.HasPermissionAsync(base.User, "Tasks_Delete") || base.User.IsInRole("Admin");
		bool canDeleteOwn = await _permissionService.HasPermissionAsync(base.User, "Tasks_DeleteOwn");
		base.ViewBag.CanDeleteTask = canDeleteAny || (canDeleteOwn && task.CreatedById == currentUserId2);
		if (_003C_003Eo__13._003C_003Ep__4 == null)
		{
			_003C_003Eo__13._003C_003Ep__4 = CallSite<Func<CallSite, object, bool, object>>.Create(Binder.SetMember(CSharpBinderFlags.None, "CanPreviewAttachment", typeof(TasksController), new CSharpArgumentInfo[2]
			{
				CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null),
				CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.UseCompileTimeType, null)
			}));
		}
		target = _003C_003Eo__13._003C_003Ep__4.Target;
		_003C_003Ep__ = _003C_003Eo__13._003C_003Ep__4;
		viewBag = base.ViewBag;
		bool flag5 = isBypass || UserHasAccess(task);
		bool flag6 = flag5;
		if (!flag6)
		{
			flag6 = await _permissionService.HasPermissionAsync(base.User, "Tasks_PreviewAttachment");
		}
		target(_003C_003Ep__, viewBag, flag6);
		if (_003C_003Eo__13._003C_003Ep__5 == null)
		{
			_003C_003Eo__13._003C_003Ep__5 = CallSite<Func<CallSite, object, bool, object>>.Create(Binder.SetMember(CSharpBinderFlags.None, "CanDeleteAttachment", typeof(TasksController), new CSharpArgumentInfo[2]
			{
				CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null),
				CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.UseCompileTimeType, null)
			}));
		}
		target = _003C_003Eo__13._003C_003Ep__5.Target;
		_003C_003Ep__ = _003C_003Eo__13._003C_003Ep__5;
		viewBag = base.ViewBag;
		target(_003C_003Ep__, viewBag, await _permissionService.HasPermissionAsync(base.User, "Tasks_DeleteAttachment") || isBypass);
		base.ViewBag.CanChangeStatus = true; // All authenticated users can change task status
		base.ViewBag.CanAddComment = true;
		if (_003C_003Eo__13._003C_003Ep__8 == null)
		{
			_003C_003Eo__13._003C_003Ep__8 = CallSite<Func<CallSite, object, bool, object>>.Create(Binder.SetMember(CSharpBinderFlags.None, "CanEditTask", typeof(TasksController), new CSharpArgumentInfo[2]
			{
				CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null),
				CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.UseCompileTimeType, null)
			}));
		}
		target = _003C_003Eo__13._003C_003Ep__8.Target;
		_003C_003Ep__ = _003C_003Eo__13._003C_003Ep__8;
		viewBag = base.ViewBag;
		bool flag7 = isBypass;
		bool flag8 = flag7;
		if (!flag8)
		{
			flag8 = await _permissionService.HasPermissionAsync(base.User, "Tasks_EditAny");
		}
		bool flag9 = flag8;
		if (!flag9)
		{
			flag9 = await _permissionService.HasPermissionAsync(base.User, "Tasks_Manage");
		}
		target(_003C_003Ep__, viewBag, flag9);
		return View(task);
	}

	public async Task<IActionResult> Create(int? projectId)
	{
		if (!await _permissionService.HasPermissionAsync(base.User, ServiceCore.Constants.Permissions.Tasks_Create))
		{
			return Forbid();
		}

		if (projectId.HasValue)
		{
			int pId = projectId.Value;
			Project project = _context.Projects.Include((Project p) => p.TeamMembers).Include((Project p) => p.FollowUpMembers).Include((Project p) => p.ExecutiveMembers)
				.FirstOrDefault((Project p) => p.Id == pId);
			if (project == null)
			{
				return NotFound();
			}
			int userId = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
			base.ViewData["ProjectId"] = new SelectList(_context.Projects, "Id", "Name", projectId);
			base.ViewData["MilestoneId"] = new SelectList(_context.Milestones.Where((Milestone m) => m.ProjectId == pId), "Id", "Title");
			ViewDataDictionary viewData = base.ViewData;
			viewData["AvailableAssignees"] = await GetAvailableAssigneesAsync(pId);
			await PopulateTaskOversightUsersAsync(pId);
			base.ViewBag.ProjectName = project.Name;
		}
		else
		{
			int userId2 = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
			IQueryable<Project> queryable = _context.Projects.AsQueryable();
			base.ViewData["ProjectId"] = new SelectList(queryable, "Id", "Name", projectId);
			base.ViewData["MilestoneId"] = new SelectList(_context.Milestones, "Id", "Title");
			List<User> value = await _userSelectionService.GetTeamMemberCandidatesAsync(base.User);
			base.ViewData["AvailableAssignees"] = value;
			await PopulateTaskOversightUsersAsync(projectId.GetValueOrDefault());
		}
		return View(new ProjectTask
		{
			ProjectId = projectId.GetValueOrDefault()
		});
	}

	[HttpGet]
	public async Task<IActionResult> CheckTitleUnique(int projectId, string title, int? excludeId)
	{
		if (projectId <= 0 || string.IsNullOrWhiteSpace(title))
		{
			return Json(new
			{
				isUnique = true
			});
		}
		string normalized = title.Trim().ToLower();
		return Json(new
		{
			isUnique = !(await _context.ProjectTasks.AnyAsync((ProjectTask t) => t.ProjectId == projectId && t.Title.ToLower().Trim() == normalized && (!((int?)excludeId).HasValue || t.Id != ((int?)excludeId).Value)))
		});
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Create([Bind(new string[] { "Title,Description,Status,Priority,DueDate,ProjectId,AssigneeId,MilestoneId" })] ProjectTask task, int[] assigneeIds, int[] followUpIds, int[] execIds)
	{
		if (!await _permissionService.HasPermissionAsync(base.User, ServiceCore.Constants.Permissions.Tasks_Create))
		{
			return Forbid();
		}

		if (!await _context.Projects.AnyAsync(p => p.Id == task.ProjectId))
		{
			return NotFound();
		}

		if (await TaskTitleExistsAsync(task.ProjectId, task.Title))
		{
			base.ModelState.AddModelError("Title", "Task name already exists. Please choose a different name.");
		}
		bool flag = assigneeIds != null && assigneeIds.Length != 0;
		bool flag2 = flag;
		if (flag2)
		{
			flag2 = !(await AreValidTaskAssigneeIdsAsync(task.ProjectId, assigneeIds));
		}
		if (flag2)
		{
			base.ModelState.AddModelError(string.Empty, "One or more selected assignees are not valid.");
		}
		if (!(await AreValidTaskPeopleIdsAsync(task.ProjectId, followUpIds, execIds)))
		{
			base.ModelState.AddModelError(string.Empty, "One or more selected follow-up or executive members are not valid.");
		}
		if (base.ModelState.IsValid)
		{
			int value = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
			task.CreatedById = value;
			task.Title = task.Title.Trim();
			task.CreatedAt = CairoTime.Now;
			task.UpdatedAt = null;
			if (assigneeIds != null && assigneeIds.Length != 0)
			{
				List<int> localIds = assigneeIds.ToList();
				foreach (User item in await _context.Users.Where((User u) => u.IsActive && localIds.Contains(u.Id)).ToListAsync())
				{
					task.Assignees.Add(item);
				}
				if (!task.AssigneeId.HasValue || !Enumerable.Contains(assigneeIds, task.AssigneeId.Value))
				{
					task.AssigneeId = assigneeIds[0];
				}
			}
			if (followUpIds != null && followUpIds.Length != 0)
			{
				List<int> localIds2 = followUpIds.ToList();
				foreach (User item2 in await _context.Users.Where((User u) => u.IsActive && localIds2.Contains(u.Id)).ToListAsync())
				{
					task.FollowUpMembers.Add(item2);
				}
			}
			if (execIds != null && execIds.Length != 0)
			{
				List<int> localIds3 = execIds.ToList();
				foreach (User item3 in await _context.Users.Where((User u) => u.IsActive && localIds3.Contains(u.Id)).ToListAsync())
				{
					task.ExecutiveMembers.Add(item3);
				}
			}
			_context.Add(task);
			await _context.SaveChangesAsync();
			await AuditTaskAsync("Task.Created", task, null, new
			{
				Title = task.Title,
				ProjectId = task.ProjectId,
				Assignees = task.Assignees.Select((User a) => new { a.Id, a.Name, a.Email }).ToArray(),
				FollowUpMembers = task.FollowUpMembers.Select((User a) => new { a.Id, a.Name, a.Email }).ToArray(),
				ExecutiveMembers = task.ExecutiveMembers.Select((User a) => new { a.Id, a.Name, a.Email }).ToArray()
			});
			string projectName = (await _context.Projects.FindAsync(task.ProjectId))?.Name ?? "N/A";
			string viewUrl = $"{base.HttpContext.Request.Scheme}://{base.HttpContext.Request.Host}/Tasks/Details/{task.Id}";
			var recipients = GetTargetNotificationRecipients(task, includeCreator: false);
			foreach (User recipient in recipients)
			{
				if (!string.IsNullOrEmpty(recipient.Email))
				{
					string body = $"\r\n                                <div style='font-family: Arial, sans-serif; padding: 20px; max-width: 600px;'>\r\n                                    <h2 style='color:#0d6efd;'>New Task Notification</h2>\r\n                                    <p><strong>Task:</strong> {task.Title}</p>\r\n                                    <p><strong>Project:</strong> {projectName}</p>\r\n                                    <p><strong>Priority:</strong> {task.Priority ?? "Normal"}</p>\r\n                                    <p><strong>Due Date:</strong> {task.DueDate?.ToShortDateString() ?? "Not set"}</p>\r\n                                    <hr style='border:none;border-top:1px solid #dee2e6;margin:16px 0;'/>\r\n                                    <h3 style='font-size:1rem;'>Description</h3>\r\n                                    <p style='color:#555;'>{task.Description}</p>\r\n                                    <br/>\r\n                                    <p>\r\n                                        <a href='{viewUrl}'\r\n                                           style='display:inline-block;padding:10px 20px;background-color:#0d6efd;color:#fff;text-decoration:none;border-radius:6px;font-weight:bold;'>\r\n                                            View Task\r\n                                        </a>\r\n                                    </p>\r\n                                </div>";
					await _emailService.SendEmailAsync(recipient.Email, $"Task Created: #{task.Id} — {task.Title}", body);
				}
			}
			return RedirectToAction("Index", new
			{
				projectId = task.ProjectId
			});
		}
		await PopulateTaskFormDropdownsAsync(task.ProjectId, task.MilestoneId, assigneeIds);
		return View(task);
	}

	public async Task<IActionResult> Edit(int? id)
	{
		if (!id.HasValue)
		{
			return NotFound();
		}
		int taskId = id.Value;
		ProjectTask task = await _context.ProjectTasks.Include((ProjectTask t) => t.Project).ThenInclude((Project p) => p.TeamMembers).Include((ProjectTask t) => t.Project)
			.ThenInclude((Project p) => p.FollowUpMembers)
			.Include((ProjectTask t) => t.Project)
			.ThenInclude((Project p) => p.ExecutiveMembers)
			.Include((ProjectTask t) => t.Assignees)
			.Include((ProjectTask t) => t.FollowUpMembers)
			.Include((ProjectTask t) => t.ExecutiveMembers)
			.Include((ProjectTask t) => t.Attachments)
			.FirstOrDefaultAsync((ProjectTask t) => t.Id == taskId);
		if (task == null)
		{
			return NotFound();
		}
		if (!(await CanEditTaskAsync(task)))
		{
			return Forbid();
		}
		base.ViewData["ProjectId"] = new SelectList(_context.Projects, "Id", "Name", task.ProjectId);
		List<User> items = await _userSelectionService.GetSelectableUsersAsync(base.User);
		base.ViewData["AssigneeId"] = new SelectList(items, "Id", "Name", task.AssigneeId);
		base.ViewData["MilestoneId"] = new SelectList(_context.Milestones.Where((Milestone m) => m.ProjectId == task.ProjectId), "Id", "Title", task.MilestoneId);
		ViewDataDictionary viewData = base.ViewData;
		viewData["AvailableAssignees"] = await GetAvailableAssigneesAsync(task.ProjectId);
		await PopulateTaskOversightUsersAsync(task.ProjectId);
		base.ViewData["SelectedAssignees"] = task.Assignees.Select((User a) => a.Id).ToArray();
		base.ViewData["SelectedFollowUpMembers"] = task.FollowUpMembers.Select((User a) => a.Id).ToArray();
		base.ViewData["SelectedExecutiveMembers"] = task.ExecutiveMembers.Select((User a) => a.Id).ToArray();
		return View(task);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Edit(int id, [Bind(new string[] { "Id,Title,Description,Status,Priority,DueDate,ProjectId,AssigneeId,MilestoneId" })] ProjectTask task, int[] assigneeIds, int[] followUpIds, int[] execIds, IList<IFormFile> files)
	{
		if (id != task.Id)
		{
			return NotFound();
		}
		ProjectTask existingTask = await _context.ProjectTasks.Include((ProjectTask t) => t.Project).ThenInclude((Project p) => p.TeamMembers).Include((ProjectTask t) => t.Project)
			.ThenInclude((Project p) => p.FollowUpMembers)
			.Include((ProjectTask t) => t.Project)
			.ThenInclude((Project p) => p.ExecutiveMembers)
			.Include((ProjectTask t) => t.Assignees)
			.Include((ProjectTask t) => t.FollowUpMembers)
			.Include((ProjectTask t) => t.ExecutiveMembers)
			.Include((ProjectTask t) => t.Attachments)
			.FirstOrDefaultAsync((ProjectTask t) => t.Id == id);
		if (existingTask == null)
		{
			return NotFound();
		}
		if (!(await CanEditTaskAsync(existingTask)))
		{
			return Forbid();
		}
		if (await TaskTitleExistsAsync(task.ProjectId, task.Title, task.Id))
		{
			base.ModelState.AddModelError("Title", "Task name already exists. Please choose a different name.");
		}
		bool flag = assigneeIds != null && assigneeIds.Length != 0;
		bool flag2 = flag;
		if (flag2)
		{
			flag2 = !(await AreValidTaskAssigneeIdsAsync(task.ProjectId, assigneeIds));
		}
		if (flag2)
		{
			base.ModelState.AddModelError(string.Empty, "One or more selected assignees are not valid.");
		}
		if (!(await AreValidTaskPeopleIdsAsync(task.ProjectId, followUpIds, execIds)))
		{
			base.ModelState.AddModelError(string.Empty, "One or more selected follow-up or executive members are not valid.");
		}
		if (base.ModelState.IsValid)
		{
			try
			{
				string oldStatus = existingTask.Status ?? "";
				var oldSnapshot = new
				{
					Title = existingTask.Title,
					Description = existingTask.Description,
					Status = existingTask.Status,
					Priority = existingTask.Priority,
					DueDate = existingTask.DueDate,
					ProjectId = existingTask.ProjectId,
					AssigneeId = existingTask.AssigneeId,
					Assignees = existingTask.Assignees.Select((User a) => new { a.Id, a.Name, a.Email }).ToArray(),
					FollowUpMembers = existingTask.FollowUpMembers.Select((User a) => new { a.Id, a.Name, a.Email }).ToArray(),
					ExecutiveMembers = existingTask.ExecutiveMembers.Select((User a) => new { a.Id, a.Name, a.Email }).ToArray()
				};
				bool flag3 = await _permissionService.HasPermissionAsync(base.User, "Tasks_EditContent");
				if (!flag3)
				{
					flag3 = await _permissionService.HasPermissionAsync(base.User, "Tasks_Edit");
				}
				bool canEditContent = flag3 || base.User.IsInRole("Admin");
				bool flag4 = await _permissionService.HasPermissionAsync(base.User, "Tasks_EditTeam") || base.User.IsInRole("Admin");
				if (!canEditContent && !flag4)
				{
					return Forbid();
				}
				if (canEditContent)
				{
					existingTask.Title = task.Title.Trim();
					existingTask.Description = task.Description;
					existingTask.Status = task.Status;
					existingTask.Priority = task.Priority;
					existingTask.DueDate = task.DueDate;
					existingTask.MilestoneId = task.MilestoneId;
					existingTask.ProjectId = task.ProjectId;
				}
				if (flag4)
				{
					existingTask.AssigneeId = task.AssigneeId;
					existingTask.Assignees.Clear();
					if (assigneeIds != null && assigneeIds.Length != 0)
					{
						List<int> localIds = assigneeIds.ToList();
						foreach (User item in await _context.Users.Where((User u) => u.IsActive && localIds.Contains(u.Id)).ToListAsync())
						{
							existingTask.Assignees.Add(item);
						}
					}
					existingTask.FollowUpMembers.Clear();
					if (followUpIds != null && followUpIds.Length != 0)
					{
						List<int> localIds2 = followUpIds.ToList();
						foreach (User item2 in await _context.Users.Where((User u) => u.IsActive && localIds2.Contains(u.Id)).ToListAsync())
						{
							existingTask.FollowUpMembers.Add(item2);
						}
					}
					existingTask.ExecutiveMembers.Clear();
					if (execIds != null && execIds.Length != 0)
					{
						List<int> localIds3 = execIds.ToList();
						foreach (User item3 in await _context.Users.Where((User u) => u.IsActive && localIds3.Contains(u.Id)).ToListAsync())
						{
							existingTask.ExecutiveMembers.Add(item3);
						}
					}
				}
				existingTask.UpdatedAt = CairoTime.Now;
				if (files != null && files.Count > 0)
				{
					int currentUserId = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
					foreach (IFormFile file in files.Where((IFormFile f) => f != null && f.Length > 0))
					{
						string filePath = await SaveTaskUploadAsync(file, existingTask.Id);
						_context.Attachments.Add(new Attachment
						{
							FileName = file.FileName,
							FilePath = filePath,
							FileSize = file.Length,
							Status = "Ready",
							UploadedAt = CairoTime.Now,
							ProjectTaskId = existingTask.Id,
							UserId = currentUserId
						});
					}
				}
				await _context.SaveChangesAsync();
				await AuditTaskAsync("Task.Updated", existingTask, oldSnapshot, new
				{
					Title = existingTask.Title,
					Description = existingTask.Description,
					Status = existingTask.Status,
					Priority = existingTask.Priority,
					DueDate = existingTask.DueDate,
					ProjectId = existingTask.ProjectId,
					AssigneeId = existingTask.AssigneeId,
					Assignees = existingTask.Assignees.Select((User a) => new { a.Id, a.Name, a.Email }).ToArray(),
					FollowUpMembers = existingTask.FollowUpMembers.Select((User a) => new { a.Id, a.Name, a.Email }).ToArray(),
					ExecutiveMembers = existingTask.ExecutiveMembers.Select((User a) => new { a.Id, a.Name, a.Email }).ToArray()
				});
				var updateRecipients = GetTargetNotificationRecipients(existingTask, includeCreator: false);
				string updateViewUrl = $"{base.HttpContext.Request.Scheme}://{base.HttpContext.Request.Host}/Tasks/Details/{existingTask.Id}";
				string updaterName = base.User.Identity?.Name ?? "A user";
				foreach (User recipient in updateRecipients)
				{
					if (!string.IsNullOrEmpty(recipient.Email))
					{
						string body = $"\r\n                            <div style='font-family: Arial, sans-serif; padding: 20px; max-width: 600px;'>\r\n                                <h2 style='color:#0d6efd;'>Task Updated Notification</h2>\r\n                                <p><strong>Task:</strong> {existingTask.Title}</p>\r\n                                <p><strong>Project:</strong> {existingTask.Project?.Name ?? "N/A"}</p>\r\n                                <p><strong>Updated By:</strong> {updaterName}</p>\r\n                                <p><strong>Status:</strong> {existingTask.Status ?? "Open"}</p>\r\n                                <p><strong>Priority:</strong> {existingTask.Priority ?? "Normal"}</p>\r\n                                <hr style='border:none;border-top:1px solid #dee2e6;margin:16px 0;'/>\r\n                                <p><a href='{updateViewUrl}' style='display:inline-block;padding:10px 20px;background-color:#0d6efd;color:#fff;text-decoration:none;border-radius:6px;font-weight:bold;'>View Task</a></p>\r\n                            </div>";
						await _emailService.SendEmailAsync(recipient.Email, $"Task Updated: #{existingTask.Id} — {existingTask.Title}", body);
					}
				}
			}
			catch (DbUpdateConcurrencyException)
			{
				if (!TaskExists(task.Id))
				{
					return NotFound();
				}
				throw;
			}
			return RedirectToAction("Index", new
			{
				projectId = task.ProjectId
			});
		}
		await PopulateTaskFormDropdownsAsync(task.ProjectId, task.MilestoneId, assigneeIds);
		base.ViewData["SelectedFollowUpMembers"] = followUpIds ?? Array.Empty<int>();
		base.ViewData["SelectedExecutiveMembers"] = execIds ?? Array.Empty<int>();
		return View(task);
	}

	public async Task<IActionResult> Delete(int? id)
	{
		if (!id.HasValue)
		{
			return NotFound();
		}
		int taskId = id.Value;
		ProjectTask projectTask = await _context.ProjectTasks.Include((ProjectTask t) => t.Project).ThenInclude((Project p) => p.TeamMembers).Include((ProjectTask t) => t.Assignee)
			.Include((ProjectTask t) => t.Assignees)
			.FirstOrDefaultAsync((ProjectTask m) => m.Id == taskId);
		if (projectTask == null)
		{
			return NotFound();
		}
		bool canDeleteAny = await _permissionService.HasPermissionAsync(base.User, "Tasks_Delete") || base.User.IsInRole("Admin");
		bool canDeleteOwn = await _permissionService.HasPermissionAsync(base.User, "Tasks_DeleteOwn");
		if (!canDeleteAny && !(canDeleteOwn && IsTaskCreator(projectTask)))
		{
			return Forbid();
		}
		return View(projectTask);
	}

	[HttpPost]
	[ActionName("Delete")]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> DeleteConfirmed(int id)
	{
		ProjectTask task = await _context.ProjectTasks.Include((ProjectTask t) => t.Project).ThenInclude((Project p) => p.TeamMembers).Include((ProjectTask t) => t.Assignees)
			.FirstOrDefaultAsync((ProjectTask t) => t.Id == id);
		if (task == null)
		{
			return NotFound();
		}
		bool canDeleteAny = await _permissionService.HasPermissionAsync(base.User, "Tasks_Delete") || base.User.IsInRole("Admin");
		bool canDeleteOwn = await _permissionService.HasPermissionAsync(base.User, "Tasks_DeleteOwn");
		if (!canDeleteAny && !(canDeleteOwn && IsTaskCreator(task)))
		{
			return Forbid();
		}
		await AuditTaskAsync("Task.Deleted", task, new
		{
			Title = task.Title,
			ProjectId = task.ProjectId,
			Assignees = task.Assignees.Select((User a) => new { a.Id, a.Name, a.Email }).ToArray()
		});
		_context.ProjectTasks.Remove(task);
		await _context.SaveChangesAsync();
		return RedirectToAction("Index", new
		{
			projectId = task.ProjectId
		});
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> AddComment(int taskId, string content, IList<IFormFile> attachments)
	{
		ProjectTask task = await _context.ProjectTasks.Include((ProjectTask t) => t.Creator).Include((ProjectTask t) => t.Project).ThenInclude((Project p) => p.TeamMembers)
			.Include((ProjectTask t) => t.Project)
			.ThenInclude((Project p) => p.FollowUpMembers)
			.Include((ProjectTask t) => t.Project)
			.ThenInclude((Project p) => p.ExecutiveMembers)
			.Include((ProjectTask t) => t.Assignees)
			.Include((ProjectTask t) => t.FollowUpMembers)
			.Include((ProjectTask t) => t.ExecutiveMembers)
			.FirstOrDefaultAsync((ProjectTask t) => t.Id == taskId);
		if (task == null)
		{
			return NotFound();
		}
		int userId = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
		if (!UserHasAccess(task))
		{
			return Forbid();
		}
		List<Attachment> savedAttachments = new List<Attachment>();
		string firstAttachmentPath = null;
		string firstAttachmentFileName = null;
		if (attachments != null && attachments.Count > 0)
		{
			foreach (IFormFile attachment in attachments.Where((IFormFile f) => f != null && f.Length > 0))
			{
				try
				{
					string text = await SaveTaskUploadAsync(attachment, taskId);
					if (firstAttachmentPath == null)
					{
						firstAttachmentPath = text;
					}
					if (firstAttachmentFileName == null)
					{
						firstAttachmentFileName = attachment.FileName;
					}
					savedAttachments.Add(new Attachment
					{
						FileName = attachment.FileName,
						FilePath = text,
						UploadedAt = CairoTime.Now,
						ProjectTaskId = taskId,
						UserId = userId
					});
				}
				catch (Exception ex) when (IsStorageAccessException(ex))
				{
					base.TempData["Error"] = GetStorageErrorMessage();
					return RedirectToAction("Details", new
					{
						id = taskId
					});
				}
			}
		}
		Comment comment = new Comment
		{
			ProjectTaskId = taskId,
			Content = content,
			UserId = userId,
			CreatedAt = CairoTime.Now,
			AttachmentPath = firstAttachmentPath,
			AttachmentFileName = firstAttachmentFileName
		};
		_context.Comments.Add(comment);
		_context.Attachments.AddRange(savedAttachments);
		await _context.SaveChangesAsync();
		await AuditTaskAsync("Task.CommentAdded", task, null, new
		{
			CommentId = comment.Id,
			HasAttachments = (savedAttachments.Count > 0),
			Attachments = savedAttachments.Select((Attachment a) => new { a.Id, a.FileName, a.FilePath }).ToArray()
		});
		var commentRecipients = GetAllTeamMembersForCommentNotification(task);
		int currentUserId = userId;
		commentRecipients = commentRecipients.Where(u => u.Id != currentUserId).ToList();

		string commenterName = base.User.Identity?.Name ?? "A user";
		string attachmentInfoHtml = ((savedAttachments.Count > 0) ? ("<p><strong>Attachments:</strong><br/>" + string.Join("<br/>", savedAttachments.Select((Attachment a) => WebUtility.HtmlEncode(a.FileName))) + "</p>") : string.Empty);
		string commentBody = $"\r\n                    <div style='font-family: Arial, sans-serif; padding: 20px;'>\r\n                        <h2>New Comment on Task: #{task.Id}</h2>\r\n                        <p><strong>Task:</strong> {task.Title}</p>\r\n                        <p><strong>Comment By:</strong> {commenterName}</p>\r\n                        <hr />\r\n                        <h3>Comment:</h3>\r\n                        <p>{WebUtility.HtmlEncode(content)}</p>\r\n                        {attachmentInfoHtml}\r\n                        <br />\r\n                        <p><a href='{base.HttpContext.Request.Scheme}://{base.HttpContext.Request.Host}/Tasks/Details/{task.Id}' style='padding: 10px 15px; background-color: #0d6efd; color: white; text-decoration: none; border-radius: 5px;'>View Task</a></p>\r\n                    </div>";

		foreach (User item in commentRecipients)
		{
			await _emailService.SendEmailAsync(item.Email, "New Comment on Task: " + task.Title, commentBody);
		}

		if (!string.IsNullOrWhiteSpace(content))
		{
			var matches = System.Text.RegularExpressions.Regex.Matches(content, @"@([\w\.\-]+)");
			var mentionedUsernames = matches.Select(m => m.Groups[1].Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
			if (mentionedUsernames.Any())
			{
				var mentionedUsers = await _context.Users
					.AsNoTracking()
					.Where(u => u.IsActive)
					.Where(u => mentionedUsernames.Contains(u.Name) || mentionedUsernames.Contains(u.AdUsername) || mentionedUsernames.Contains(u.Email))
					.Where(u => u.Id != currentUserId && !string.IsNullOrWhiteSpace(u.Email))
					.ToListAsync();

				foreach (var mentionedUser in mentionedUsers)
				{
					string mentionBody = $"\r\n                        <div style='font-family: Arial, sans-serif; padding: 20px; max-width: 600px;'>\r\n                            <h2 style='color:#0d6efd;'>You were mentioned in a Task Comment</h2>\r\n                            <p><strong>Task:</strong> #{task.Id} — {task.Title}</p>\r\n                            <p><strong>Mentioned By:</strong> {commenterName}</p>\r\n                            <hr style='border:none;border-top:1px solid #dee2e6;margin:16px 0;'/>\r\n                            <p style='color:#333;font-style:italic;'>\"{WebUtility.HtmlEncode(content)}\"</p>\r\n                            <br/>\r\n                            <p><a href='{base.HttpContext.Request.Scheme}://{base.HttpContext.Request.Host}/Tasks/Details/{task.Id}' style='display:inline-block;padding:10px 20px;background-color:#0d6efd;color:#fff;text-decoration:none;border-radius:6px;font-weight:bold;'>View Task</a></p>\r\n                        </div>";
					await _emailService.SendEmailAsync(mentionedUser.Email, $"You were mentioned on Task: #{task.Id} — {task.Title}", mentionBody);
				}
			}
		}

		return RedirectToAction("Details", new
		{
			id = taskId
		});
	}

	[HttpPost]
	public async Task<IActionResult> UploadAttachment(int taskId, IList<IFormFile> files)
	{
		int uploadUserId = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
		bool flag = await _permissionService.HasPermissionAsync(base.User, "Tasks_UploadAttachment") || await _permissionService.HasPermissionAsync(base.User, "Tasks_Manage") || base.User.IsInRole("Admin");
		bool flag2 = flag;
		bool flag3 = flag2;
		if (!flag3)
		{
			flag3 = await _permissionService.HasPermissionAsync(base.User, "Tasks_UploadAttachment");
		}
		bool flag4 = flag3;
		if (!flag4)
		{
			ProjectTask projectTask = await _context.ProjectTasks.Include((ProjectTask t) => t.FollowUpMembers).Include((ProjectTask t) => t.ExecutiveMembers).FirstOrDefaultAsync((ProjectTask t) => t.Id == taskId);
			flag4 = (projectTask != null && projectTask.FollowUpMembers.Any((User m) => m.Id == uploadUserId)) || (projectTask?.ExecutiveMembers.Any((User m) => m.Id == uploadUserId) ?? false);
		}
		if (!flag4)
		{
			return Forbid();
		}
		IAntiforgery service = base.HttpContext.RequestServices.GetService<IAntiforgery>();
		try
		{
			await service.ValidateRequestAsync(base.HttpContext);
		}
		catch
		{
			return BadRequest("Invalid token");
		}
		ProjectTask task = await _context.ProjectTasks
			.Include((ProjectTask t) => t.Creator)
			.Include((ProjectTask t) => t.Assignee)
			.Include((ProjectTask t) => t.Assignees)
			.Include((ProjectTask t) => t.FollowUpMembers)
			.Include((ProjectTask t) => t.ExecutiveMembers)
			.FirstOrDefaultAsync((ProjectTask t) => t.Id == taskId);
		if (task == null)
		{
			return NotFound();
		}
		if (files == null || files.Count == 0)
		{
			if (base.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
			{
				return BadRequest("No files received.");
			}
			return RedirectToAction("Details", new
			{
				id = taskId
			});
		}
		int userId = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
		int savedCount = 0;
		foreach (IFormFile file in files)
		{
			if (file != null && file.Length != 0L)
			{
				string filePath;
				try
				{
					filePath = await SaveTaskUploadAsync(file, taskId);
				}
				catch (Exception ex) when (IsStorageAccessException(ex))
				{
					return StatusCode(503, GetStorageErrorMessage());
				}
				Attachment entity = new Attachment
				{
					FileName = file.FileName,
					FilePath = filePath,
					UploadedAt = CairoTime.Now,
					ProjectTaskId = taskId,
					UserId = userId
				};
				_context.Attachments.Add(entity);
				savedCount++;
			}
		}
		await _context.SaveChangesAsync();
		await AuditTaskAsync("Task.AttachmentsUploaded", task, null, new
		{
			Count = savedCount,
			Files = (from f in files
				where f != null && f.Length > 0
				select new { f.FileName, f.Length }).ToArray()
		});
		if (savedCount > 0)
		{
			var uploadRecipients = GetTargetNotificationRecipients(task, includeCreator: true);
			string uploaderName = base.User.Identity?.Name ?? "A user";
			string filesHtml = string.Join("<br/>", from f in files
				where f != null && f.Length > 0
				select "• " + f.FileName);
			string body = $"\r\n                    <div style='font-family: Arial, sans-serif; padding: 20px;'>\r\n                        <h2>New File(s) Uploaded to Task: #{task.Id}</h2>\r\n                        <p><strong>Task:</strong> {task.Title}</p>\r\n                        <p><strong>Uploaded By:</strong> {uploaderName}</p>\r\n                        <p><strong>Files ({savedCount}):</strong></p>\r\n                        <p>{filesHtml}</p>\r\n                        <br />\r\n                        <p><a href='{base.HttpContext.Request.Scheme}://{base.HttpContext.Request.Host}/Tasks/Details/{task.Id}' style='padding: 10px 15px; background-color: #0d6efd; color: white; text-decoration: none; border-radius: 5px;'>View Task</a></p>\r\n                    </div>";

			foreach (User recipient in uploadRecipients)
			{
				if (!string.IsNullOrEmpty(recipient.Email))
				{
					await _emailService.SendEmailAsync(recipient.Email, "New File(s) Uploaded to Task: " + task.Title, body);
				}
			}
		}
		if (base.Request.Headers["X-Requested-With"] == "XMLHttpRequest" || !string.IsNullOrEmpty(base.Request.Headers["RequestVerificationToken"]))
		{
			return Ok(new
			{
				count = savedCount
			});
		}
		return RedirectToAction("Details", new
		{
			id = taskId
		});
	}

	private async Task<string> SaveTaskUploadAsync(IFormFile file, int taskId)
	{
		if (file.Length <= 0 || file.Length > 500L * 1024 * 1024
			|| !FileUploadSecurity.IsAllowedExtension(file.FileName)
			|| !await FileUploadSecurity.HasKnownSignatureAsync(file))
			throw new InvalidDataException("The selected file type or content is not allowed.");

		string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
		foreach (string folder in _taskFileStorage.GetWritableTaskFolders(taskId).Distinct<string>(StringComparer.OrdinalIgnoreCase))
		{
			try
			{
				Directory.CreateDirectory(folder);
				string probe = Path.Combine(folder, ".write-test");
				await System.IO.File.WriteAllTextAsync(probe, "ok");
				System.IO.File.Delete(probe);
				string physicalPath = Path.Combine(folder, fileName);
				await using (FileStream stream = new FileStream(physicalPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
				{
					await file.CopyToAsync(stream);
				}
				return _taskFileStorage.ToStoredPath(physicalPath, taskId, fileName);
			}
			catch (Exception ex) when (IsStorageAccessException(ex))
			{
				base.HttpContext.RequestServices.GetService<ILogger<TasksController>>()?.LogWarning(ex, "Task attachment target is not writable: {Folder}", folder);
			}
		}
		throw new UnauthorizedAccessException("No writable task attachment storage path is available.");
	}

	private string ToSharedNodePath(string path)
	{
		string text = _configuration["Storage:NodeSharePath"];
		if (string.IsNullOrWhiteSpace(text) || path.StartsWith("\\\\", StringComparison.OrdinalIgnoreCase))
		{
			return path;
		}
		string text2 = _env.WebRootPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
		if (!path.StartsWith(text2, StringComparison.OrdinalIgnoreCase))
		{
			return path;
		}
		string path2 = path.Substring(text2.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
		return Path.Combine(text, "wwwroot", path2);
	}

	private string ResolveAttachmentPath(string? storedPath)
	{
		if (string.IsNullOrWhiteSpace(storedPath))
		{
			return string.Empty;
		}
		string text = _configuration["Storage:SharedPath"];
		string nodeSharePath = _configuration["Storage:NodeSharePath"];
		List<string> list = new List<string>();
		if (storedPath.StartsWith("\\\\", StringComparison.OrdinalIgnoreCase))
		{
			list.Add(storedPath);
			list.Add(_taskFileStorage.GetPhysicalPathForCanonicalPath(storedPath));
			AddLocalNodeCandidate(storedPath, nodeSharePath, list);
		}
		else if (Path.IsPathRooted(storedPath))
		{
			list.Add(storedPath);
			string fileName = Path.GetFileName(storedPath);
			if (!string.IsNullOrWhiteSpace(fileName))
			{
				list.Add(Path.Combine(_env.WebRootPath, "uploads", fileName));
				list.Add(Path.Combine(_env.WebRootPath, "Uploads", fileName));
				if (!string.IsNullOrWhiteSpace(text))
				{
					list.Add(Path.Combine(text, "uploads", fileName));
					list.Add(Path.Combine(text, "Tasks", fileName)); list.Add(Path.Combine(text, fileName));
				}
			}
		}
		else
		{
			string text2 = storedPath.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
			list.Add(Path.Combine(_env.WebRootPath, text2));
			if (!string.IsNullOrWhiteSpace(text))
			{
				list.Add(Path.Combine(text, text2));
				if (text2.StartsWith("uploads" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || text2.StartsWith("Uploads" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
				{
					list.Add(Path.Combine(text, "uploads", Path.GetFileName(text2))); list.Add(Path.Combine(text, Path.GetFileName(text2)));
				}
			}
		}
		foreach (string item in list.Where((string c) => !string.IsNullOrWhiteSpace(c)).Distinct<string>(StringComparer.OrdinalIgnoreCase))
		{
			if (System.IO.File.Exists(item))
			{
				return item;
			}
		}
		return list.FirstOrDefault() ?? storedPath;
	}

	private void AddLocalNodeCandidate(string storedPath, string? nodeSharePath, List<string> candidates)
	{
		if (!string.IsNullOrWhiteSpace(nodeSharePath) && storedPath.StartsWith(nodeSharePath, StringComparison.OrdinalIgnoreCase))
		{
			string text = storedPath.Substring(nodeSharePath.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
			if (text.StartsWith("wwwroot", StringComparison.OrdinalIgnoreCase))
			{
				text = text.Substring("wwwroot".Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
				candidates.Add(Path.Combine(_env.WebRootPath, text));
			}
			else
			{
				candidates.Add(Path.Combine(_env.ContentRootPath, text));
			}
		}
	}

	private static bool IsStorageAccessException(Exception ex)
	{
		if (ex is UnauthorizedAccessException || ex is IOException)
		{
			return true;
		}
		return false;
	}

	private static string GetStorageErrorMessage()
	{
		return "The attachment could not be saved because WData and the local fallback storage are not writable. Please contact IT support.";
	}

	[HttpGet]
	public async Task<IActionResult> DownloadAttachment(int id)
	{
		Attachment attachment = await _context.Attachments.Include((Attachment a) => a.ProjectTask).ThenInclude((ProjectTask t) => t.Project).ThenInclude((Project p) => p.TeamMembers)
			.Include((Attachment a) => a.ProjectTask)
			.ThenInclude((ProjectTask t) => t.Project)
			.ThenInclude((Project p) => p.FollowUpMembers)
			.Include((Attachment a) => a.ProjectTask)
			.ThenInclude((ProjectTask t) => t.Project)
			.ThenInclude((Project p) => p.ExecutiveMembers)
			.Include((Attachment a) => a.ProjectTask)
			.ThenInclude((ProjectTask t) => t.Assignees)
			.Include((Attachment a) => a.ProjectTask)
			.ThenInclude((ProjectTask t) => t.FollowUpMembers)
			.Include((Attachment a) => a.ProjectTask)
			.ThenInclude((ProjectTask t) => t.ExecutiveMembers)
			.FirstOrDefaultAsync((Attachment a) => a.Id == id);
		if (attachment == null || attachment.Status != "Ready")
		{
			return NotFound();
		}
		if (!(await _permissionService.HasPermissionAsync(base.User, "Tasks_DownloadAttachment")) && !base.User.IsInRole("Admin") && (attachment.ProjectTask == null || !UserHasAccess(attachment.ProjectTask)))
		{
			return Forbid();
		}
		string physicalPath = ResolveAttachmentPath(attachment.FilePath);
		if (!System.IO.File.Exists(physicalPath))
		{
			return NotFound();
		}
		string contentType = GetContentType(physicalPath);
		await AuditTaskAsync("Task.AttachmentDownloaded", attachment.ProjectTask, null, new
		{
			AttachmentId = attachment.Id,
			FileName = attachment.FileName,
			FilePath = attachment.FilePath
		});
		return PhysicalFile(physicalPath, contentType, attachment.FileName, enableRangeProcessing: true);
	}

	[HttpGet]
	public async Task<IActionResult> DownloadCommentAttachment(int id)
	{
		Comment comment = await _context.Comments.Include((Comment c) => c.ProjectTask).ThenInclude((ProjectTask t) => t.Project).ThenInclude((Project p) => p.TeamMembers)
			.Include((Comment c) => c.ProjectTask)
			.ThenInclude((ProjectTask t) => t.Project)
			.ThenInclude((Project p) => p.FollowUpMembers)
			.Include((Comment c) => c.ProjectTask)
			.ThenInclude((ProjectTask t) => t.Project)
			.ThenInclude((Project p) => p.ExecutiveMembers)
			.Include((Comment c) => c.ProjectTask)
			.ThenInclude((ProjectTask t) => t.Assignees)
			.Include((Comment c) => c.ProjectTask)
			.ThenInclude((ProjectTask t) => t.FollowUpMembers)
			.Include((Comment c) => c.ProjectTask)
			.ThenInclude((ProjectTask t) => t.ExecutiveMembers)
			.FirstOrDefaultAsync((Comment c) => c.Id == id);
		if (comment == null || string.IsNullOrWhiteSpace(comment.AttachmentPath))
		{
			return NotFound();
		}
		if (!(await _permissionService.HasPermissionAsync(base.User, "Tasks_DownloadAttachment")) && !base.User.IsInRole("Admin") && (comment.ProjectTask == null || !UserHasAccess(comment.ProjectTask)))
		{
			return Forbid();
		}
		string physicalPath = ResolveAttachmentPath(comment.AttachmentPath);
		if (!System.IO.File.Exists(physicalPath))
		{
			return NotFound();
		}
		string fileName = ((!string.IsNullOrWhiteSpace(comment.AttachmentFileName)) ? comment.AttachmentFileName : Path.GetFileName(physicalPath));
		string contentType = GetContentType(physicalPath);
		await _auditLogService.LogAsync(base.User, base.HttpContext, "Task.CommentAttachmentDownloaded", "Comment", comment.Id.ToString(), null, new { comment.ProjectTaskId, comment.AttachmentFileName, comment.AttachmentPath });
		return PhysicalFile(physicalPath, contentType, fileName, enableRangeProcessing: true);
	}

	[HttpGet]
	public async Task<IActionResult> PreviewAttachment(int id)
	{
		Attachment attachment = await _context.Attachments.Include((Attachment a) => a.ProjectTask).ThenInclude((ProjectTask t) => t.Project).ThenInclude((Project p) => p.TeamMembers)
			.Include((Attachment a) => a.ProjectTask)
			.ThenInclude((ProjectTask t) => t.Project)
			.ThenInclude((Project p) => p.FollowUpMembers)
			.Include((Attachment a) => a.ProjectTask)
			.ThenInclude((ProjectTask t) => t.Project)
			.ThenInclude((Project p) => p.ExecutiveMembers)
			.Include((Attachment a) => a.ProjectTask)
			.ThenInclude((ProjectTask t) => t.Assignees)
			.Include((Attachment a) => a.ProjectTask)
			.ThenInclude((ProjectTask t) => t.FollowUpMembers)
			.Include((Attachment a) => a.ProjectTask)
			.ThenInclude((ProjectTask t) => t.ExecutiveMembers)
			.FirstOrDefaultAsync((Attachment a) => a.Id == id);
		if (attachment == null || attachment.Status != "Ready")
		{
			return NotFound();
		}
		if (!(await _permissionService.HasPermissionAsync(base.User, "Tasks_PreviewAttachment")) && !base.User.IsInRole("Admin") && (attachment.ProjectTask == null || !UserHasAccess(attachment.ProjectTask)))
		{
			return Forbid();
		}
		string text = ResolveAttachmentPath(attachment.FilePath);
		if (!System.IO.File.Exists(text))
		{
			return NotFound();
		}
		string contentType = GetContentType(text);
		if (IsOfficeContentType(contentType))
		{
			string text2 = base.HttpContext.RequestServices.GetService<IConfiguration>()?.GetValue<string>("Storage:PublicBaseUrl");
			if (string.IsNullOrEmpty(text2))
			{
				return Content("PublicBaseUrl is not configured for Office Online Viewer.");
			}
			string stringToEscape = $"{text2.TrimEnd('/')}/Tasks/DownloadAttachmentPublic?id={id}";
			string url = "https://view.officeapps.live.com/op/view.aspx?src=" + Uri.EscapeDataString(stringToEscape);
			return Json(new
			{
				type = "office",
				url = url
			});
		}
		if (!IsPreviewableContentType(contentType) && !IsVideoContentType(contentType))
		{
			return Content("Preview is not available for this file type. Please download the attachment.");
		}
		if (IsVideoContentType(contentType))
		{
			return PhysicalFile(text, contentType, enableRangeProcessing: true);
		}
		base.Response.Headers["Content-Disposition"] = "inline; filename=\"" + attachment.FileName + "\"";
		return PhysicalFile(text, contentType, enableRangeProcessing: true);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> DeleteAttachment(int attachmentId, int taskId)
	{
		bool canDelete = await _permissionService.HasPermissionAsync(base.User, "Tasks_DeleteAttachment") || base.User.IsInRole("Admin");
		Attachment attachment = await _context.Attachments.FindAsync(attachmentId);
		if (attachment == null || attachment.ProjectTaskId != taskId)
		{
			return NotFound();
		}
		int num = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
		if (!canDelete && attachment.UserId != num)
		{
			return Forbid();
		}
		string text = ResolveAttachmentPath(attachment.FilePath);
		try
		{
			if (System.IO.File.Exists(text))
			{
				System.IO.File.Delete(text);
			}
		}
		catch (Exception exception)
		{
			base.HttpContext.RequestServices.GetService<ILogger<TasksController>>()?.LogWarning(exception, "Could not delete attachment file.");
		}
		_context.Attachments.Remove(attachment);
		await _context.SaveChangesAsync();
		base.TempData["Success"] = "Attachment deleted successfully.";
		return RedirectToAction("Details", new
		{
			id = taskId
		});
	}

	[HttpGet]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> DownloadAttachmentPublic(int id)
	{
		Attachment attachment = await _context.Attachments.FindAsync(id);
		if (attachment == null || attachment.Status != "Ready")
		{
			return NotFound();
		}
		var task = await _context.ProjectTasks
			.Include(t => t.Assignees)
			.Include(t => t.FollowUpMembers)
			.Include(t => t.ExecutiveMembers)
			.Include(t => t.Project)
				.ThenInclude(p => p.TeamMembers)
			.Include(t => t.Project)
				.ThenInclude(p => p.FollowUpMembers)
			.Include(t => t.Project)
				.ThenInclude(p => p.ExecutiveMembers)
			.FirstOrDefaultAsync(t => t.Id == attachment.ProjectTaskId);
		if (task == null || !UserHasAccess(task))
		{
			return NotFound();
		}

		string text = ResolveAttachmentPath(attachment.FilePath);
		if (!System.IO.File.Exists(text))
		{
			return NotFound();
		}
		string contentType = GetContentType(text);
		return PhysicalFile(text, contentType, enableRangeProcessing: true);
	}

	private static string GetContentType(string path)
	{
		switch (Path.GetExtension(path).ToLowerInvariant())
		{
		case ".pdf":
			return "application/pdf";
		case ".doc":
			return "application/msword";
		case ".docx":
			return "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
		case ".xls":
			return "application/vnd.ms-excel";
		case ".xlsx":
			return "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
		case ".ppt":
			return "application/vnd.ms-powerpoint";
		case ".pptx":
			return "application/vnd.openxmlformats-officedocument.presentationml.presentation";
		case ".png":
			return "image/png";
		case ".jpg":
		case ".jpeg":
			return "image/jpeg";
		case ".gif":
			return "image/gif";
		case ".mp4":
			return "video/mp4";
		case ".webm":
			return "video/webm";
		case ".mkv":
			return "video/x-matroska";
		case ".avi":
			return "video/x-msvideo";
		case ".mov":
			return "video/quicktime";
		case ".txt":
			return "text/plain";
		case ".zip":
			return "application/zip";
		case ".rar":
			return "application/x-rar-compressed";
		case ".7z":
			return "application/x-7z-compressed";
		default:
			return "application/octet-stream";
		}
	}

	private static bool IsPreviewableContentType(string contentType)
	{
		if (!(contentType == "application/pdf") && !contentType.StartsWith("image/"))
		{
			return contentType == "text/plain";
		}
		return true;
	}

	private static bool IsVideoContentType(string contentType)
	{
		return contentType.StartsWith("video/");
	}

	private static bool IsOfficeContentType(string contentType)
	{
		switch (contentType)
		{
		default:
			return contentType == "application/vnd.openxmlformats-officedocument.presentationml.presentation";
		case "application/msword":
		case "application/vnd.openxmlformats-officedocument.wordprocessingml.document":
		case "application/vnd.ms-excel":
		case "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet":
		case "application/vnd.ms-powerpoint":
			return true;
		}
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> SendReminder(int id)
	{
		ProjectTask task = await _context.ProjectTasks.Include((ProjectTask t) => t.Project).Include((ProjectTask t) => t.Assignees).Include((ProjectTask t) => t.Assignee)
			.FirstOrDefaultAsync((ProjectTask t) => t.Id == id);
		if (task == null)
		{
			return NotFound();
		}
		if (!UserHasAccess(task))
		{
			return Forbid();
		}
		List<User> list = task.Assignees.ToList();
		if (!list.Any() && task.Assignee != null)
		{
			list.Add(task.Assignee);
		}
		int sentCount = 0;
		foreach (User item in list)
		{
			if (!string.IsNullOrEmpty(item.Email))
			{
				string body = $"Hello {item.Name},<br><br>This is a reminder for your active task: <strong>{task.Title}</strong> in project <strong>{task.Project?.Name}</strong>.<br>Status: {task.Status}<br>Due Date: {task.DueDate?.ToShortDateString() ?? "None"}<br><br>Please review and update its progress.";
				await _emailService.SendEmailAsync(item.Email, "Task Reminder: " + task.Title, body);
				sentCount++;
			}
		}
		base.TempData["Success"] = $"Reminder emails sent to {sentCount} assignee(s).";
		return RedirectToAction("Details", new { id });
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> UpdateStatus(int id, string status)
	{
		ProjectTask task = await _context.ProjectTasks.Include((ProjectTask t) => t.Project).Include((ProjectTask t) => t.Assignees).Include((ProjectTask t) => t.FollowUpMembers)
			.Include((ProjectTask t) => t.ExecutiveMembers)
			.FirstOrDefaultAsync((ProjectTask t) => t.Id == id);
		if (task == null)
		{
			return NotFound();
		}
		int userId = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
		// All authenticated users can update task status
		string[] source = new string[5] { "Not Started", "In Progress", "Done", "Cancelled", "On Hold" };
		if (!Enumerable.Contains(source, status))
		{
			base.TempData["Error"] = "Invalid status value.";
			return RedirectToAction("Details", new { id });
		}
		string oldStatus = task.Status ?? "";
		task.Status = status;
		task.UpdatedAt = CairoTime.Now;
		await _context.SaveChangesAsync();
		await AuditTaskAsync("Task.StatusUpdated", task, new
		{
			Status = oldStatus
		}, new
		{
			Status = status
		});
		if (oldStatus != "Done" && status == "Done")
		{
			User teamLead = await _context.Users.FindAsync(task.Project?.TeamLeadId);
			if (teamLead != null && !string.IsNullOrEmpty(teamLead.Email))
			{
				User user = await _context.Users.FindAsync(userId);
				string body = $"Hello {teamLead.Name},<br><br>The task <strong>'{task.Title}'</strong> has been marked as <strong>Completed</strong> by {user?.Name ?? "a user"}.";
				await _emailService.SendEmailAsync(teamLead.Email, "Task Completed: " + task.Title, body);
			}
		}
		base.TempData["Success"] = "Task status updated successfully.";
		return RedirectToAction("Details", new { id });
	}

	private async Task<bool> TaskTitleExistsAsync(int projectId, string title, int? excludeTaskId = null)
	{
		if (projectId <= 0 || string.IsNullOrWhiteSpace(title))
		{
			return false;
		}
		string normalized = title.Trim().ToLower();
		return await _context.ProjectTasks.AnyAsync((ProjectTask t) => t.ProjectId == projectId && t.Title.ToLower().Trim() == normalized && (!((int?)excludeTaskId).HasValue || t.Id != ((int?)excludeTaskId).Value));
	}

	private async Task<List<User>> GetAvailableAssigneesAsync(int projectId)
	{
		List<User> candidates = await _userSelectionService.GetTeamMemberCandidatesAsync(base.User);
		if (projectId <= 0)
		{
			return candidates;
		}
		Project project = await _context.Projects.Include((Project p) => p.TeamMembers).AsNoTracking().FirstOrDefaultAsync((Project p) => p.Id == projectId);
		if (project == null)
		{
			return candidates;
		}
		HashSet<int> memberIds = (from m in _userSelectionService.FilterActiveUsers(project.TeamMembers)
			select m.Id).ToHashSet();
		return candidates.Where((User u) => memberIds.Contains(u.Id)).ToList();
	}

	private async Task<bool> AreValidTaskAssigneeIdsAsync(int projectId, IEnumerable<int> userIds)
	{
		List<int> ids = userIds?.Distinct().ToList() ?? new List<int>();
		if (ids.Count == 0)
		{
			return true;
		}
		HashSet<int> allowedIds = (await GetAvailableAssigneesAsync(projectId)).Select((User u) => u.Id).ToHashSet();
		return ids.All((int id) => allowedIds.Contains(id));
	}

	private async Task PopulateTaskFormDropdownsAsync(int projectId, int? milestoneId = null, int[]? selectedAssigneeIds = null)
	{
		int userId = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
		bool flag = base.User.IsInRole("Admin")
			|| await _permissionService.HasPermissionAsync(base.User, ServiceCore.Constants.Permissions.Tasks_Create);
		IQueryable<Project> queryable = _context.Projects.AsQueryable();
		if (!flag)
		{
			queryable = queryable.Where((Project p) => p.OwnerId == (int?)userId || p.TeamLeadId == (int?)userId || p.CreatorId == (int?)userId || p.TeamMembers.Any((User tm) => tm.Id == userId) || p.FollowUpMembers.Any((User tm) => tm.Id == userId) || p.ExecutiveMembers.Any((User tm) => tm.Id == userId));
		}
		base.ViewData["ProjectId"] = new SelectList(queryable, "Id", "Name", projectId);
		base.ViewData["MilestoneId"] = new SelectList(_context.Milestones.Where((Milestone m) => m.ProjectId == projectId), "Id", "Title", milestoneId);
		ViewDataDictionary viewData = base.ViewData;
		viewData["AvailableAssignees"] = await GetAvailableAssigneesAsync(projectId);
		await PopulateTaskOversightUsersAsync(projectId);
		if (selectedAssigneeIds != null)
		{
			base.ViewData["SelectedAssignees"] = selectedAssigneeIds;
		}
	}

	private async Task<bool> AreValidTaskPeopleIdsAsync(int projectId, params int[][] userIdGroups)
	{
		List<int> ids = (userIdGroups ?? Array.Empty<int[]>()).Where((int[] group) => group != null).SelectMany((int[] group) => group).Distinct()
			.ToList();
		if (ids.Count == 0)
		{
			return true;
		}
		HashSet<int> allowedIdsSet = (await (from u in _context.Users
			where u.IsActive
			select u.Id).ToListAsync()).ToHashSet();
		return ids.All((int id) => allowedIdsSet.Contains(id));
	}

	private async Task PopulateTaskOversightUsersAsync(int projectId)
	{
		List<User> value;
		if (projectId > 0)
		{
			Project project = await _context.Projects.Include((Project p) => p.TeamMembers).Include((Project p) => p.FollowUpMembers).Include((Project p) => p.ExecutiveMembers)
				.AsNoTracking()
				.FirstOrDefaultAsync((Project p) => p.Id == projectId);
			if (project != null)
			{
				HashSet<User> projectUsers = new HashSet<User>();
				foreach (User teamMember in project.TeamMembers)
				{
					projectUsers.Add(teamMember);
				}
				foreach (User followUpMember in project.FollowUpMembers)
				{
					projectUsers.Add(followUpMember);
				}
				foreach (User executiveMember in project.ExecutiveMembers)
				{
					projectUsers.Add(executiveMember);
				}
				if (project.OwnerId.HasValue)
				{
					User user = await _context.Users.FindAsync(project.OwnerId.Value);
					if (user != null)
					{
						projectUsers.Add(user);
					}
				}
				if (project.TeamLeadId.HasValue)
				{
					User user2 = await _context.Users.FindAsync(project.TeamLeadId.Value);
					if (user2 != null)
					{
						projectUsers.Add(user2);
					}
				}
				value = (from u in projectUsers
					where u.IsActive && u.Role != "Admin" && u.Role != "Team Leader"
					orderby u.Department, u.Name
					select u).ToList();
			}
			else
			{
				value = new List<User>();
			}
		}
		else
		{
			value = await (from u in _context.Users.AsNoTracking()
				where u.IsActive && u.Role != "Admin" && u.Role != "Team Leader"
				orderby u.Department, u.Name
				select u).ToListAsync();
		}
		base.ViewData["FollowUpUsers"] = value;
		base.ViewData["ExecutiveUsers"] = value;
	}

	private static bool IsFollowUpRole(string? role)
	{
		if (string.IsNullOrWhiteSpace(role))
		{
			return false;
		}
		string text = role.Replace("-", string.Empty).Replace(" ", string.Empty);
		return text.Equals("FollowUp", StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsExecutiveRole(string? role)
	{
		if (!string.IsNullOrWhiteSpace(role))
		{
			return role.Equals("Executive", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	private bool TaskExists(int id)
	{
		return _context.ProjectTasks.Any((ProjectTask e) => e.Id == id);
	}

	private async Task<bool> CanEditTaskAsync(ProjectTask task)
	{
		if (!UserHasAccess(task))
		{
			return false;
		}
		if (base.User.IsInRole("Admin"))
		{
			return true;
		}
		int userId = int.Parse(base.User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier") ?? "0");
		bool flag = await _permissionService.HasPermissionAsync(base.User, "Tasks_EditAny");
		if (!flag)
		{
			flag = await _permissionService.HasPermissionAsync(base.User, "Tasks_Manage");
		}
		if (flag)
		{
			return true;
		}
		bool flag2 = await _permissionService.HasPermissionAsync(base.User, "Tasks_EditOwn");
		if (!flag2)
		{
			flag2 = await _permissionService.HasPermissionAsync(base.User, "Tasks_Edit");
		}
		if (!flag2)
		{
			return false;
		}
		return task.CreatedById == userId || task.AssigneeId == userId || task.Assignees.Any((User a) => a.Id == userId) || (task.Project != null && (task.Project.OwnerId == userId || task.Project.TeamLeadId == userId));
	}
}
