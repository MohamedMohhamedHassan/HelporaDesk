# Phase 8 – SG_Portal_DB Schema Assessment

Decision: **PARTIAL / NO DATABASE ACCESS**

## Connection target

Active ServiceCore and VacanciesPortal configuration target exactly `MP-SERVER / SG_Portal_DB`, with `Encrypt=True` and `TrustServerCertificate=False`. Startup validation rejects another server or database. No database connection was attempted.

## EF Core structure

The primary context is `ServiceCore/Data/ServiceCoreDbContext.cs`. It contains the following entity sets, which are the application’s expected schema surface:

`Tickets`, `TicketLinks`, `DataProtectionKeys`, `Problems`, `ProblemIncidents`, `ProblemActivities`, `Projects`, `Users`, `RolePermissions`, `Permissions`, `UserRoles`, `UserAccessScopes`, `Companies`, `CompanyDepartmentMappings`, `CompanyLocationMappings`, `UserCompanyMemberships`, `UserCompanyMembershipEvents`, `CompanyDepartmentMappingHistory`, `CompanyLocationMappingHistory`, `ProjectCompanyMappingHistory`, `CompanyMappingAudits`, `CompanyAccessControlStates`, `RolePermissionHistory`, `UserLoginAttempts`, `UserMfaOtps`, `KanbanCards`, `Articles`, `Departments`, `AssetCategories`, `AssetAssignments`, `AssetMaintenances`, `AssetHistories`, `Approvals`, `Roles`, `TicketCategories`, `TicketPriorities`, `TicketStatuses`, `TicketComments`, `TicketAttachments`, `Assets`, `Settings`, `Locations`, `AssetStatuses`, `ProjectTasks`, `Milestones`, `Comments`, `ActivityLogs`, `Attachments`, `TaskUploadSessions`, `Notifications`, `HelpChatConversations`, `HelpChatMessages`, `HelpChatAttachments`, `Solutions`, `SolutionTopics`, `SolutionAttachments`, `Vendors`, `ContractTypes`, `Contracts`, `ContractAttachments`, `ContractApprovals`, `ContractPayments`, `ContractRenewals`, `ContractExtraLimits`, `ContractHistories`, `ChangeRequests`, `ChangeApprovals`, `ChangeTasks`, `ChangeActivities`, `ChangeAssets`, `AiStudioSessions`, `AiStudioMessages`, `MonitoringAgents`, `MonitoringLogs`, `ActiveDirectoryUsers`, `ActiveDirectoryGroups`, `ActiveDirectoryOrganizationalUnits`, `ActiveDirectoryUserGroups`, `GroupPolicies`, `PolicyMappings`, `EffectivePermissionSnapshots`, `SyncJobs`, `AuditLogs`, `ActiveDirectoryAuditEvents`, `AdComputers`, `AdOrganizationalUnits`, `AdGroupPolicyObjects`, `AdGpoLinks`, `OpenVacancies`, and `VacancyApplications`.

The context defines foreign keys, indexes, unique constraints, and a mixture of `NoAction` and cascade delete behaviors. These relationships require live-schema verification before applying any change.

## Migration inventory

There are 70 migration implementation files across `ServiceCore/Migrations` and `ServiceCore/Data/Migrations`, ordered by timestamp from `20260204174352_InitialCreate` through `20261209100000_AddAppendOnlyAccessHistorySafe`, plus the model snapshot. Migration files and the snapshot are unchanged relative to HEAD.

## Compatibility limitation

The live schema cannot be inferred safely from source. No database metadata, migration history table, row counts, constraints, indexes, or data samples were read. Any difference between EF expectations and SG_Portal_DB remains unverified.

## Data-integrity risks

- Older migrations include forward `DropColumn`, rename, and raw SQL operations.
- Some rollback methods contain table/column drops; rollback is not automatically data-safe.
- A migration containing `UpdateData` exists and requires row/value review.
- Existing foreign keys and cascade behaviors may affect related records.
- The two newest “Safe” migrations are additive table/column/index changes with empty `Down` methods, but still require live-schema and uniqueness checks.

No migration was executed and no data was modified.
