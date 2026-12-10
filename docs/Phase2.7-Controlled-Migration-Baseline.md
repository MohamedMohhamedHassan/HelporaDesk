# Phase 2.7 — Controlled EF Core Migration Baseline

## Recommendation

**Preparation strategy: GO.**

**Database baseline creation and migration execution: NO-GO until the schema fingerprint is independently reviewed and approved by a DBA.**

No database changes were made in Phase 2.7. The old database was not accessed.

## Target evidence

The target is `SG_Portal_DB` on `MP-SERVER`. The Phase 2.6 backup was verified before this strategy review.

The target currently contains:

- 88 user tables.
- Approximately 190,770 aggregate rows.
- 88 key constraints.
- 137 foreign keys.
- 74 foreign keys with non-`NO_ACTION` delete behavior.
- An existing `__EFMigrationsHistory` table with zero rows.

Important existing row counts recorded without reading business contents:

| Table | Rows |
|---|---:|
| Users | 81 |
| Projects | 23 |
| ProjectTasks | 249 |
| Tickets | 8 |
| Contracts | 10 |
| ContractPayments | 10 |
| RolePermissions | 1,857 |
| Departments | 25 |
| Locations | 7 |

### Existing table inventory

The target table inventory includes:

`ActiveDirectoryAuditEvents`, `ActiveDirectoryGroups`, `ActiveDirectoryOrganizationalUnits`, `ActiveDirectoryUserGroups`, `ActiveDirectoryUsers`, `ActivityLogs`, `AdComputers`, `AdGpoLinks`, `AdGroupPolicyObjects`, `AdOrganizationalUnits`, `AiStudioMessages`, `AiStudioSessions`, `Approvals`, `Articles`, `AspNetCache`, `AssetAssignments`, `AssetCategories`, `AssetHistories`, `AssetMaintenances`, `Assets`, `AssetStatuses`, `Attachments`, `AuditLogs`, `ChangeActivities`, `ChangeApprovals`, `ChangeAssets`, `ChangeRequests`, `ChangeTasks`, `Comments`, `ContractApprovals`, `ContractAttachments`, `ContractExtraLimits`, `ContractHistories`, `ContractPayments`, `ContractRenewals`, `Contracts`, `ContractTypes`, `DataProtectionKeys`, `Departments`, `EffectivePermissionSnapshots`, `GroupPolicies`, `HelpChatAttachments`, `HelpChatConversations`, `HelpChatMessages`, `KanbanCards`, `Locations`, `Milestones`, `MonitoringAgents`, `MonitoringLogs`, `Notifications`, `OpenVacancies`, `Permissions`, `PolicyMappings`, `ProblemActivities`, `ProblemIncidents`, `Problems`, `ProjectExecutiveMembers`, `ProjectFollowUpMembers`, `Projects`, `ProjectTasks`, `ProjectTeamMembers`, `RoleAccessScopes`, `RolePermissions`, `Roles`, `Settings`, `SolutionAttachments`, `Solutions`, `SolutionTopics`, `SyncJobs`, `TaskAssignees`, `TaskExecutiveMembers`, `TaskFollowUpMembers`, `TaskUploadSessions`, `TicketAttachments`, `TicketCategories`, `TicketComments`, `TicketLinks`, `TicketPriorities`, `TicketStatuses`, `Tickets`, `UserAccessScopes`, `UserLoginAttempts`, `UserMfaOtps`, `UserRoles`, `Users`, `VacancyApplications`, and `Vendors`.

## Current EF model comparison

`ServiceCoreDbContext` defines DbSets for the company and history model types, including:

- `Companies`
- `CompanyAccessControlStates`
- `CompanyDepartmentMappings`
- `CompanyLocationMappings`
- `UserCompanyMemberships`
- `CompanyMappingAudits`
- `UserCompanyMembershipEvents`
- `CompanyDepartmentMappingHistory`
- `CompanyLocationMappingHistory`
- `ProjectCompanyMappingHistory`
- `RolePermissionHistory`

`Project.CompanyId` is nullable in the current model. `ProjectTask` does not have a separate `CompanyId`; task ownership is intended to derive from its parent project.

The new company/history relationships are configured with `DeleteBehavior.NoAction`, and the current model defines a unique `(UserId, CompanyId)` index for current memberships.

## Exact missing schema objects

The following objects are defined by the current code but absent from `SG_Portal_DB`:

| Object | Status |
|---|---|
| `Companies` | Missing |
| `CompanyAccessControlStates` | Missing |
| `CompanyDepartmentMappings` | Missing |
| `CompanyLocationMappings` | Missing |
| `UserCompanyMemberships` | Missing |
| `CompanyMappingAudits` | Missing |
| `UserCompanyMembershipEvents` | Missing |
| `CompanyDepartmentMappingHistory` | Missing |
| `CompanyLocationMappingHistory` | Missing |
| `ProjectCompanyMappingHistory` | Missing |
| `RolePermissionHistory` | Missing |
| `Projects.CompanyId` | Missing |

No existing business table should be altered to infer or populate company ownership during baseline creation.

## Historical migration review

The repository contains 37 main-context migration classes and one separate data-protection migration class. Historical migrations remain unchanged.

The historical chain cannot be replayed safely because it contains operations such as:

- Dropping ticket columns and tables.
- Renaming and rewriting existing fields.
- Updating existing project and task values.
- Inserting permission rows.
- Deleting permission rows in rollback code.
- Numerous destructive `Down()` operations.
- Existing cascade-delete relationships.

The empty migration history does not prove that any historical data migration was incomplete. Schema presence can establish only schema evidence, not whether a historical data transformation was executed.

Historical data-migration status must therefore be recorded as **unknown/not replayable** unless independent DBA evidence exists.

## Snapshot reconciliation

The current `ServiceCoreDbContextModelSnapshot` does not contain:

- Any company entity.
- Any mapping entity.
- Any append-only history entity.
- `Projects.CompanyId`.

The two latest migration classes are manually present but do not have synchronized designer/snapshot metadata. This means the snapshot cannot currently be used as a complete, trusted representation of the target or current application model.

The snapshot must be reconciled offline in source control after the target fingerprint is approved. It must not be regenerated against production or used to hide missing historical lineage.

## Proposed baseline architecture

The recommended approach is a separate, evidence-backed migration lineage for the copied database:

1. Produce a signed schema fingerprint of `SG_Portal_DB` containing tables, columns, types, nullability, keys, indexes, defaults, checks, foreign keys, delete actions, and identity definitions. Do not include business-record contents.
2. Compare that fingerprint with all historical migration `Up()` operations and the pre-company EF model.
3. Classify every historical operation as verified schema, verified data transformation, absent, conflicting, or unknown.
4. Treat unknown historical data transformations as completed/unknown for lineage purposes, but never replay them.
5. Create a dedicated migration assembly or context for the copied-database lineage. Historical migrations remain in the repository but are not in the executable migration path for this database.
6. Add one official, DBA-approved baseline migration representing the verified existing schema. Its purpose is lineage recognition, not historical recreation. It must not claim that historical data transformations occurred.
7. Use a baseline snapshot that exactly matches the verified pre-company target schema.
8. Follow the baseline with only reviewed additive migrations for the missing company/history objects.
9. Configure and test the application against the dedicated lineage before any target execution.

A baseline record is legitimate only when it corresponds to an official migration in the dedicated lineage, has an attached schema fingerprint and DBA approval, and is applied as part of the approved migration process. It must not be a fabricated list of historical migration IDs inserted to make EF skip work.

## Proposed additive migrations

The approved additive changes are:

### Company mapping foundation

- Add nullable `Projects.CompanyId`.
- Create `Companies`.
- Create `CompanyAccessControlStates`.
- Create `CompanyDepartmentMappings`.
- Create `CompanyLocationMappings`.
- Create `UserCompanyMemberships`.
- Create `CompanyMappingAudits`.
- Add reviewed indexes and non-cascading foreign keys.

### Append-only access history

- Create `UserCompanyMembershipEvents`.
- Create `CompanyDepartmentMappingHistory`.
- Create `CompanyLocationMappingHistory`.
- Create `ProjectCompanyMappingHistory`.
- Create `RolePermissionHistory`.
- Add reviewed non-unique history indexes.

These migrations must not seed companies, assign users, map departments, map locations, assign projects, or modify existing permissions. Provisioning and mapping remain separate reviewed operations.

## SQL safety review requirements

Before any execution:

- Use an explicit connection whose database is exactly `SG_Portal_DB`.
- Create and verify a new full copy-only backup without overwriting an existing backup.
- Generate SQL offline for only the dedicated baseline/additive range.
- Inspect every statement manually.
- Reject `DELETE`, `DROP TABLE`, `DROP COLUMN`, `TRUNCATE`, destructive `UPDATE`, data replacement, and unreviewed cascade actions.
- Preflight object existence and definition conflicts; abort on conflict instead of overwriting.
- Confirm every new foreign key uses the approved non-cascading behavior.
- Apply no historical migration whose data effect is unknown.
- Do not insert old migration IDs into `__EFMigrationsHistory`.
- Record before/after aggregate counts for critical tables.

## Backup and rollback strategy

- Retain the verified Phase 2.6 backup permanently according to the DBA retention policy.
- Create a new unique backup immediately before any future baseline/additive execution.
- Do not use migration `Down()` methods as rollback.
- If execution fails, stop and preserve the failed state for diagnosis.
- Restore the pre-change backup to a separate recovery database for comparison; do not overwrite the target automatically.
- Any target restoration or cutover requires a separate DBA approval.

## Final decision

| Area | Decision |
|---|---|
| Existing schema inventory | **GO — documented from target evidence** |
| Baseline strategy design | **GO — proposed for DBA review** |
| Baseline creation | **NO-GO — not executed** |
| Additive company migrations | **NO-GO — pending baseline and snapshot approval** |
| Historical migration replay | **NO-GO — prohibited** |
| Database modification | **NO-GO — none performed** |
| Deployment | **NO-GO — none performed** |

