# Phase 2.2 Safety Remediation

## Scope

This phase is source-only. It does not connect to SQL Server, execute SQL, apply or roll back a migration, enable company isolation, publish, or deploy.

## Startup safety

Normal web startup no longer executes the legacy database-initialization block. The block is guarded by `LegacyStartupDatabaseInitializationEnabled()`, which is hard-disabled and returns `false`.

The application no longer calls `Database.Migrate()` during startup. Migrations must be generated, reviewed, and applied by a separate approved deployment procedure. The application startup path must not be used as a migration runner.

The legacy block is retained only as a review artifact. It contains historical schema repair SQL and business-data maintenance SQL, including contract updates, SLA updates, and duplicate payment deletion. Because it is unreachable, none of those statements execute during normal startup. They must not be copied into a future startup path without a separate safety review.

## Append-only history

The following additive history models were added:

- `UserCompanyMembershipEvent`
- `CompanyDepartmentMappingHistory`
- `CompanyLocationMappingHistory`
- `ProjectCompanyMappingHistory`
- `RolePermissionHistory`

Existing current-state tables are retained as immutable legacy baselines. New decisions are written to history rows. Effective state is derived from the latest decision, with the legacy row used only when no history exists.

No history table has a uniqueness constraint that prevents repeated decisions for the same user, company, role, feature, department, location, or project.

The application feature gate `AccessControl:AppendOnlyHistoryEnabled` defaults to `false` when absent. This prevents code from querying the new tables before a separately reviewed schema deployment. Mapping and permission writes are rejected while the gate is disabled.

## Admin safety

- Role deletion is disabled.
- Permission deletion is disabled.
- Role editing is disabled because it would overwrite an existing role record.
- Bulk permission changes append `RolePermissionHistory` rows instead of changing existing `RolePermissions` rows.
- Existing Admin permission bypass remains in place.
- The Admin bypass is not treated as company data access.

## Additive migration proposal

`20261209100000_AddAppendOnlyAccessHistorySafe` creates only new history tables and non-unique indexes. It does not add seed records, update existing records, drop objects, delete records, or define cascade deletes. Its `Down` method is intentionally empty to avoid destructive rollback behavior.

`20261208220000_AddCompanyMappingFoundationSafe` no longer seeds hardcoded companies or enforcement state. Company master records must be provisioned explicitly through an approved administrative workflow.

## Existing database strategy

1. Do not run the historical migration chain automatically.
2. Obtain a read-only schema and migration-history inventory from the target database.
3. Reconcile the repository snapshot and migration baseline without editing historical migrations.
4. Generate an offline SQL script for only the reviewed additive changes.
5. Inspect the SQL for `DELETE`, `DROP`, `TRUNCATE`, unsafe `UPDATE`, and cascade creation.
6. Obtain explicit approval before applying anything.
7. Apply the additive schema through a controlled deployment procedure.
8. Verify row counts, keys, indexes, and foreign-key behavior before enabling `AccessControl:AppendOnlyHistoryEnabled`.
9. Provision companies explicitly; do not infer or seed company records.

Existing records, IDs, relationships, and historical permission rows must remain unchanged throughout this process.

## Fresh database strategy

Use a separately reviewed complete migration chain. Provision company records after schema creation through the administration workflow. Do not rely on hardcoded company inserts in migrations and do not enable company isolation until membership, module, role, and resource checks have been tested.

## Authorization readiness design

The future company authorization flow must evaluate these independently:

1. Explicit user/company membership.
2. Company module availability.
3. Existing role and action permission.
4. Resource ownership and parent-company boundaries.
5. Admin role-permission bypass, without bypassing company data isolation.

Project and task creation must remain available to every company when all required checks succeed; no company or role is hardcoded.

## Remaining destructive-operation inventory

These operations remain in the repository and were not silently removed because they are broader business features or historical artifacts:

- `Program.cs` contains the unreachable legacy `DELETE FROM ContractPayments` and `UPDATE TicketPriorities` statements.
- `EnterpriseSchemaInitializer.cs` contains legacy startup schema-repair SQL; it is no longer called by normal startup because the surrounding startup block is disabled.
- Historical migrations contain destructive rollback operations, cascade relationships, and the previously identified forward data changes. Historical migrations were not edited.
- Existing user-initiated delete actions remain in project, task, ticket, asset, location, solution, vacancy, notification, attachment, and chat controllers. They require a separate business-approved archival policy before being changed.
- `SharedFileStorage.cs` contains user-initiated file deletion operations for local and remote storage.
- `ServiceCoreDbContext.cs` contains pre-existing cascade relationships, including legacy access scopes, user roles, project/task memberships, contracts, and chat records.
- `UploadApiController.cs` performs a parameterized counter update for an active upload session. This is operational state mutation, not deletion or cleanup, and remains intentionally unchanged.

The Phase 2.2 changes remove the automatic startup path and the access-control-specific deletion/overwrite paths. They do not claim that unrelated user-requested business deletion has been converted to archival behavior.

## Verification

- No database connection was opened.
- No SQL was executed.
- No migration was applied or rolled back.
- No existing database data was changed or deleted.
- `dotnet build ServiceCore.slnx --no-restore -v:minimal` completed with 0 errors and 209 warnings.

The existing migration snapshot and broader repository migration baseline still require a dedicated offline reconciliation review before any migration can receive a GO decision. This phase therefore remains NO-GO for production migration and Phase 3 company isolation.
