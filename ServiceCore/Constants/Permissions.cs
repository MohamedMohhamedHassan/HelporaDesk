using System.Collections.Generic;

namespace ServiceCore.Constants
{
    public static class Permissions
    {
        // Dashboard
        public const string Dashboard_View = "Dashboard_View";
        public const string Dashboard_Admin_View = "Dashboard_Admin_View";
        public const string Dashboard_TeamLeader_View = "Dashboard_TeamLeader_View";
        public const string Dashboard_User_View = "Dashboard_User_View";

        // Tickets
        public const string Tickets_View = "Tickets_View";
        public const string Tickets_Create = "Tickets_Create";
        public const string Tickets_Edit = "Tickets_Edit";
        public const string Tickets_Delete = "Tickets_Delete";
        public const string Tickets_Manage = "Tickets_Manage";
        public const string Tickets_ViewAssigned = "Tickets_ViewAssigned";
        public const string Tickets_ViewOwn = "Tickets_ViewOwn";
        public const string Tickets_ViewAll = "Tickets_ViewAll";
        public const string Tickets_Filter = "Tickets_Filter";
        public const string Tickets_ViewAttachment = "Tickets_ViewAttachment";
        public const string Tickets_DeleteAttachment = "Tickets_DeleteAttachment";

        // Projects
        public const string Projects_View = "Projects_View";
        public const string Projects_Create = "Projects_Create";
        public const string Projects_Edit = "Projects_Edit";
        public const string Projects_Delete = "Projects_Delete";
        public const string Projects_Manage = "Projects_Manage";
        public const string Projects_ViewOnlyAssigned = "Projects_ViewOnlyAssigned";
        public const string Projects_ForceCreatorAsTeamLead = "Projects_ForceCreatorAsTeamLead";
        public const string Projects_EditAny = "Projects_EditAny";
        public const string Projects_EditOwn = "Projects_EditOwn";
        public const string Projects_EditContent = "Projects_EditContent";
        public const string Projects_EditTeam = "Projects_EditTeam";

        // Assets
        public const string Assets_View = "Assets_View";
        public const string Assets_Create = "Assets_Create";
        public const string Assets_Edit = "Assets_Edit";
        public const string Assets_Delete = "Assets_Delete";
        public const string Assets_Manage = "Assets_Manage";
        public const string Assets_Export = "Assets_Export";

        // Users
        public const string Users_View = "Users_View";
        public const string Users_Create = "Users_Create";
        public const string Users_Edit = "Users_Edit";
        public const string Users_Delete = "Users_Delete";
        public const string Users_Manage = "Users_Manage";

        // Admin
        public const string Admin_Access = "Admin_Access";
        public const string Admin_Permissions = "Admin_Permissions";
        public const string Admin_Settings = "Admin_Settings";

        // Active Directory
        public const string ActiveDirectory_View = "ActiveDirectory_View";
        public const string ActiveDirectory_Manage = "ActiveDirectory_Manage";
        public const string ActiveDirectory_Users = "ActiveDirectory_Users";
        public const string ActiveDirectory_Groups = "ActiveDirectory_Groups";
        public const string ActiveDirectory_GPO = "ActiveDirectory_GPO";
        public const string ActiveDirectory_Mapping = "ActiveDirectory_Mapping";
        public const string ActiveDirectory_Matrix = "ActiveDirectory_Matrix";
        public const string ActiveDirectory_Sync = "ActiveDirectory_Sync";
        public const string ActiveDirectory_Audit = "ActiveDirectory_Audit";

        // Solutions
        public const string Solutions_View = "Solutions_View";
        public const string Solutions_Create = "Solutions_Create";
        public const string Solutions_Edit = "Solutions_Edit";
        public const string Solutions_Delete = "Solutions_Delete";
        public const string Solutions_Manage = "Solutions_Manage";
        public const string Solutions_ViewAttachment = "Solutions_ViewAttachment";
        public const string Solutions_DeleteAttachment = "Solutions_DeleteAttachment";

        // Contracts
        public const string Contracts_View = "Contracts_View";
        public const string Contracts_Create = "Contracts_Create";
        public const string Contracts_Edit = "Contracts_Edit";
        public const string Contracts_Delete = "Contracts_Delete";
        public const string Contracts_Manage = "Contracts_Manage";
        public const string Contracts_ViewAttachment = "Contracts_ViewAttachment";
        public const string Contracts_DeleteAttachment = "Contracts_DeleteAttachment";

        // Vendors
        public const string Vendors_View = "Vendors_View";
        public const string Vendors_Create = "Vendors_Create";
        public const string Vendors_Edit = "Vendors_Edit";
        public const string Vendors_Delete = "Vendors_Delete";
        public const string Vendors_Manage = "Vendors_Manage";

        // Kanban
        public const string Kanban_View = "Kanban_View";
        public const string Kanban_Move = "Kanban_Move";
        public const string Kanban_ViewOnlyAssigned = "Kanban_ViewOnlyAssigned";

        // Reports
        public const string Reports_View = "Reports_View";
        public const string Reports_ProjectTeamPerformance = "Reports_ProjectTeamPerformance";
        public const string Reports_TeamPerformance = "Reports_TeamPerformance";

        // UI
        public const string UI_PrintReport = "UI_PrintReport";

        // Approvals
        public const string Approvals_View = "Approvals_View";
        public const string Approvals_Manage = "Approvals_Manage";

        // Help
        public const string Help_Usage = "Help_Usage";

        // Tasks
        public const string Tasks_View = "Tasks_View";
        public const string Tasks_Create = "Tasks_Create";
        public const string Tasks_Edit = "Tasks_Edit";
        public const string Tasks_Delete = "Tasks_Delete";
        public const string Tasks_DeleteOwn = "Tasks_DeleteOwn";
        public const string Tasks_Manage = "Tasks_Manage";
        public const string Tasks_ViewOnlyAssigned = "Tasks_ViewOnlyAssigned";
        public const string Tasks_UploadAttachment = "Tasks_UploadAttachment";
        public const string Tasks_DownloadAttachment = "Tasks_DownloadAttachment";
        public const string Tasks_EditAny = "Tasks_EditAny";
        public const string Tasks_EditOwn = "Tasks_EditOwn";
        public const string Tasks_EditContent = "Tasks_EditContent";
        public const string Tasks_EditTeam = "Tasks_EditTeam";
        public const string Tasks_PreviewAttachment = "Tasks_PreviewAttachment";
        public const string Tasks_DeleteAttachment = "Tasks_DeleteAttachment";

        // Problems
        public const string Problems_View = "Problems_View";
        public const string Problems_Create = "Problems_Create";
        public const string Problems_Edit = "Problems_Edit";
        public const string Problems_Delete = "Problems_Delete";
        public const string Problems_Manage = "Problems_Manage";

        // Changes
        public const string Changes_View = "Changes_View";
        public const string Changes_Create = "Changes_Create";
        public const string Changes_Edit = "Changes_Edit";
        public const string Changes_Delete = "Changes_Delete";
        public const string Changes_Manage = "Changes_Manage";

        // Locations
        public const string Locations_View = "Locations_View";
        public const string Locations_Manage = "Locations_Manage";
        public const string Locations_Delete = "Locations_Delete";

        // Activities (Audit Log)
        public const string Activities_View = "Activities_View";

        // Monitoring
        public const string Monitoring_View = "Monitoring_View";
        public const string Monitoring_Manage = "Monitoring_Manage";
        public const string Monitoring_LiveScreen = "Monitoring_LiveScreen";
        public const string Monitoring_RemoteControl = "Monitoring_RemoteControl";
        public const string Monitoring_FileExplorer = "Monitoring_FileExplorer";
        public const string Monitoring_AIUsage = "Monitoring_AIUsage";
        public const string Monitoring_Alerts = "Monitoring_Alerts";
        public const string Monitoring_Configuration = "Monitoring_Configuration";

        // Team Members visibility
        public const string TeamMembers_ViewAllDepartments = "TeamMembers_ViewAllDepartments";

        // Notifications
        public const string Notifications_View = "Notifications_View";

        // Profile
        public const string Profile_View = "Profile_View";
        public const string Profile_Edit = "Profile_Edit";

        // Search
        public const string Search_Global = "Search_Global";

        // AI Chat / Image Studio
        public const string AIChat_View = "AIChat_View";

        // Organization Chart
        public const string OrgChart_View = "OrgChart_View";
        public const string OrgChart_Create = "OrgChart_Create";
        public const string OrgChart_Edit = "OrgChart_Edit";
        public const string OrgChart_Delete = "OrgChart_Delete";

        // Open Vacancies
        public const string Vacancies_View = "Vacancies_View";
        public const string Vacancies_Create = "Vacancies_Create";
        public const string Vacancies_Edit = "Vacancies_Edit";
        public const string Vacancies_Delete = "Vacancies_Delete";

        public static readonly List<string> All = new List<string>
        {
            Dashboard_View,Dashboard_Admin_View,Dashboard_TeamLeader_View,Dashboard_User_View,
            Tickets_View, Tickets_Create, Tickets_Edit, Tickets_Delete, Tickets_Manage, Tickets_ViewAssigned, Tickets_ViewOwn, Tickets_ViewAll, Tickets_Filter, Tickets_ViewAttachment, Tickets_DeleteAttachment,
            Projects_View, Projects_Create, Projects_Edit, Projects_Delete, Projects_Manage, Projects_ViewOnlyAssigned, Projects_ForceCreatorAsTeamLead, Projects_EditAny, Projects_EditOwn, Projects_EditContent, Projects_EditTeam,
            Assets_View, Assets_Create, Assets_Edit, Assets_Delete, Assets_Manage, Assets_Export,
            Users_View, Users_Create, Users_Edit, Users_Delete, Users_Manage,
            Admin_Access, Admin_Permissions, Admin_Settings,
            ActiveDirectory_View, ActiveDirectory_Manage, ActiveDirectory_Users, ActiveDirectory_Groups, ActiveDirectory_GPO, ActiveDirectory_Mapping, ActiveDirectory_Matrix, ActiveDirectory_Sync, ActiveDirectory_Audit,
            Solutions_View, Solutions_Create, Solutions_Edit, Solutions_Delete, Solutions_Manage, Solutions_ViewAttachment, Solutions_DeleteAttachment,
            Contracts_View, Contracts_Create, Contracts_Edit, Contracts_Delete, Contracts_Manage, Contracts_ViewAttachment, Contracts_DeleteAttachment,
            Vendors_View, Vendors_Create, Vendors_Edit, Vendors_Delete, Vendors_Manage,
            Kanban_View, Kanban_Move, Kanban_ViewOnlyAssigned,
            Reports_View, Reports_ProjectTeamPerformance, Reports_TeamPerformance,
            UI_PrintReport,
            Approvals_View, Approvals_Manage,
            Help_Usage,
            Tasks_View, Tasks_Create, Tasks_Edit, Tasks_Delete, Tasks_DeleteOwn, Tasks_Manage, Tasks_ViewOnlyAssigned, Tasks_UploadAttachment, Tasks_DownloadAttachment, Tasks_EditAny, Tasks_EditOwn, Tasks_EditContent, Tasks_EditTeam, Tasks_PreviewAttachment, Tasks_DeleteAttachment,
            Problems_View, Problems_Create, Problems_Edit, Problems_Delete, Problems_Manage,
            Changes_View, Changes_Create, Changes_Edit, Changes_Delete, Changes_Manage,
            Locations_View, Locations_Manage, Locations_Delete,
            Activities_View,
            Monitoring_View, Monitoring_Manage, Monitoring_LiveScreen, Monitoring_RemoteControl, Monitoring_FileExplorer, Monitoring_AIUsage, Monitoring_Alerts, Monitoring_Configuration,
            TeamMembers_ViewAllDepartments,
            Notifications_View,
            Profile_View, Profile_Edit,
            Search_Global,
            AIChat_View,
            OrgChart_View, OrgChart_Create, OrgChart_Edit, OrgChart_Delete,
            Vacancies_View, Vacancies_Create, Vacancies_Edit, Vacancies_Delete
        };
    }
}
