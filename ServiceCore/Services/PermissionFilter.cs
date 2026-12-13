using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using ServiceCore.Constants;
using System.Security.Claims;

namespace ServiceCore.Services
{
    public class PermissionFilter : IAsyncActionFilter
    {
        private readonly IServiceProvider _serviceProvider;

        public PermissionFilter(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() != null)
            {
                await next();
                return;
            }

            if (context.HttpContext.User.Identity?.IsAuthenticated == true)
            {
                var role = context.HttpContext.User.FindFirstValue(ClaimTypes.Role);
                if (string.IsNullOrEmpty(role) || role == "Admin")
                {
                    await next();
                    return;
                }

                // Get current controller and action to determine feature key
                var controller = context.RouteData.Values["controller"]?.ToString();
                var action = context.RouteData.Values["action"]?.ToString();

                // Signing out must remain available to every authenticated user;
                // it is not a business permission.
                if (string.Equals(controller, "Account", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(action, "Logout", StringComparison.OrdinalIgnoreCase))
                {
                    await next();
                    return;
                }

                string featureKey = GetFeatureKeyForRequest(controller, action);

                // Unknown actions must fail closed. Adding a new endpoint without
                // adding a permission mapping must never grant access implicitly.
                if (string.IsNullOrWhiteSpace(featureKey))
                {
                    context.Result = new ForbidResult();
                    return;
                }

                if (!string.IsNullOrEmpty(featureKey))
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var permissionService = scope.ServiceProvider.GetRequiredService<IPermissionService>();
                        var hasPermission = await permissionService.HasPermissionAsync(context.HttpContext.User, featureKey);

                        if (!hasPermission)
                        {
                            context.Result = new ViewResult { ViewName = "AccessDenied" };
                            return;
                        }
                    }
                }
            }

            await next();
        }

        private string GetFeatureKeyForRequest(string controller, string action)
        {
            return controller switch
            {
                "Home" => Permissions.Dashboard_View,
                "Tickets" => action == "Index" ? Permissions.Tickets_View :
                             action == "Details" ? Permissions.Tickets_View : 
                             action == "Create" ? Permissions.Tickets_Create :
                             action == "Edit" ? Permissions.Tickets_Edit :
                             action == "Delete" ? Permissions.Tickets_Delete :
                             action == "ViewAttachment" ? Permissions.Tickets_ViewAttachment :
                             action == "DeleteAttachment" ? Permissions.Tickets_DeleteAttachment : Permissions.Tickets_Manage,
                "TicketsManager" => Permissions.Tickets_Manage,
                "Projects" => (action == "Index" || action == "Details") ? Permissions.Projects_View : 
                              action == "Create" ? Permissions.Projects_Create :
                              action == "Edit" ? Permissions.Projects_Edit :
                              action == "Delete" ? Permissions.Projects_Delete : 
                              Permissions.Projects_Manage,
                "Kanban" => Permissions.Kanban_View,
                "Users" => action == "Index" || action == "Details" ? Permissions.Users_View : 
                           action == "Create" || action == "Register" ? Permissions.Users_Create :
                           action == "Edit" ? Permissions.Users_Edit :
                           action == "Delete" ? Permissions.Users_Delete : Permissions.Users_Manage,
                "UsersManager" => Permissions.Users_Manage,
                "Reports" => action == "TeamPerformance" || action == "ExportTeamPerformanceCsv"
                    ? Permissions.Reports_TeamPerformance
                    : Permissions.Reports_View,
                "Assets" => action == "Index" || action == "Details" || action == "DownloadCustodyDoc" ? Permissions.Assets_View : 
                            action == "Create" ? Permissions.Assets_Create :
                            action == "Edit" ? Permissions.Assets_Edit :
                            action == "Assign" || action == "ReturnAsset" || action == "LogMaintenance" || action == "UploadCustodyDoc" || action == "DeleteCustodyDoc" ? Permissions.Assets_Edit :
                            action == "ExportExcel" ? Permissions.Assets_Export :
                            action == "Delete" ? Permissions.Assets_Delete : Permissions.Assets_Manage,
                "Approvals" => Permissions.Approvals_View,
                "Admin" => action == "ManagePermissions" ? Permissions.Admin_Permissions : Permissions.Admin_Settings,
                "Contracts" => action == "Index" || action == "Details" || action == "ExpiredStopped" || action == "ExpiringSoon" || action == "Reports" || action == "ReportPrint" || action == "ExportReportExcel" ? Permissions.Contracts_View : 
                               action == "Create" ? Permissions.Contracts_Create :
                               action == "Edit" || action == "CancelSubscription" || action == "RenewSubscription" || action == "SetFinancialPaid" ? Permissions.Contracts_Edit :
                               action == "Delete" ? Permissions.Contracts_Delete : Permissions.Contracts_Manage,
                "Solutions" => action == "Index" || action == "Details" ? Permissions.Solutions_View : 
                               action == "Create" ? Permissions.Solutions_Create :
                               action == "Edit" ? Permissions.Solutions_Edit :
                               action == "Delete" ? Permissions.Solutions_Delete : Permissions.Solutions_Manage,
                "Help" => Permissions.Help_Usage,
                "Tasks" => action == "Index" || action == "Details" ? Permissions.Tasks_View : 
                           action == "Create" ? Permissions.Tasks_Create :
                           action == "Edit" ? Permissions.Tasks_Edit :
                           action == "Delete" ? Permissions.Tasks_Delete :
                           action == "UploadAttachment" ? Permissions.Tasks_UploadAttachment :
                           action == "DownloadAttachment" || action == "DownloadAttachmentPublic" || action == "DownloadCommentAttachment" ? Permissions.Tasks_DownloadAttachment :
                           action == "PreviewAttachment" ? Permissions.Tasks_PreviewAttachment :
                           action == "DeleteAttachment" ? Permissions.Tasks_DeleteAttachment :
                           Permissions.Tasks_Manage,
                "ProjectsManager" => Permissions.Projects_Manage,
                "Settings" => Permissions.Admin_Settings,
                "Problems" => action == "Index" || action == "Details" ? Permissions.Problems_View : 
                             action == "Create" || action == "LinkIncident" ? Permissions.Problems_Create :
                             action == "Edit" || action == "UpdateRCA" ? Permissions.Problems_Edit :
                             action == "Delete" ? Permissions.Problems_Delete : Permissions.Problems_Manage,
                "Changes" => action == "Index" || action == "Details" ? Permissions.Changes_View : 
                            action == "Create" ? Permissions.Changes_Create :
                            action == "Edit" ? Permissions.Changes_Edit :
                            action == "Delete" ? Permissions.Changes_Delete : Permissions.Changes_Manage,
                "Monitoring" => action == "Index" || action == "Details" || action == "AIUsage" || action == "AppsAndSites" || action == "Alerts"
                    ? Permissions.Monitoring_View
                    : Permissions.Monitoring_Manage,
                "Locations" => action == "Index" || action == "Details" ? Permissions.Locations_View :
                              action == "Delete" ? Permissions.Locations_Delete :
                              Permissions.Locations_Manage,
                "Activities" => Permissions.Activities_View,
                "Notifications" => Permissions.Notifications_View,
                "Profile" => action == "Edit" ? Permissions.Profile_Edit : Permissions.Profile_View,
                "Search" => Permissions.Search_Global,
                "AIChat" => Permissions.AIChat_View,
                "OrgChart" => action == "Index" || action == "Profile" ? Permissions.OrgChart_View :
                              action == "AddMember" || action == "Create" ? Permissions.OrgChart_Create :
                              action == "UpdateMember" || action == "Edit" || action == "SetTop" ? Permissions.OrgChart_Edit :
                              action == "RemoveMember" || action == "Delete" ? Permissions.OrgChart_Delete :
                              Permissions.OrgChart_View,
                "Vacancies" => action == "Apply" || action == "SubmitApplication" ? string.Empty :
                               action == "Index" || action == "DownloadCv" ? Permissions.Vacancies_View :
                               action == "Create" || action == "AddApplication" ? Permissions.Vacancies_Create :
                               action == "Edit" || action == "UpdateApplicationStatus" ? Permissions.Vacancies_Edit :
                               action == "Delete" || action == "DeleteApplication" ? Permissions.Vacancies_Delete :
                               Permissions.Vacancies_View,
                _ => string.Empty
            };
        }
    }
}
