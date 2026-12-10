# Phase 2.6 — SG_Portal_DB Migration Execution Report

## Final result

**NO-GO — migration execution stopped before any schema change.**

The target database was backed up successfully, but a reliable non-destructive EF migration baseline could not be established. No migration, SQL script, migration-history insert, deployment, publish, IIS change, or application configuration change was performed.

## Target verification

- SQL Server: `MP-SERVER`
- Database: `SG_Portal_DB`
- `DB_NAME()`: `SG_Portal_DB`
- Old database: not connected to or inspected during Phase 2.6

## Backup

A unique copy-only full backup was created and verified before inspection:

`C:\Program Files\Microsoft SQL Server\MSSQL15.MSSQLSERVER\MSSQL\Backup\SG_Portal_DB_Phase26_20261209_153821.bak`

`RESTORE VERIFYONLY WITH CHECKSUM` succeeded. The backup file was not overwritten.

## Target schema fingerprint

Read-only catalog inspection of `SG_Portal_DB` found:

- `__EFMigrationsHistory` exists with **0 rows**.
- 88 user tables.
- Approximately 190,770 rows across user tables.
- 88 key constraints.
- 137 foreign keys.
- 74 foreign keys with non-`NO_ACTION` delete behavior.

Important aggregate counts before any migration attempt:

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

## Company migration comparison

The following objects are missing from `SG_Portal_DB`:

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
- `Projects.CompanyId`

The two latest migration classes are source-level additive migrations:

- `20261208220000_AddCompanyMappingFoundationSafe`
  - Adds the nullable `Projects.CompanyId` column.
  - Creates six company/mapping tables.
  - Adds indexes and foreign keys without cascade specifications.
  - Contains no seed, update, delete, drop, or destructive rollback operation.
- `20261209100000_AddAppendOnlyAccessHistorySafe`
  - Creates five append-only history tables and indexes.
  - Contains no data update, delete, drop, or cascade-delete operation.

However, applying these classes directly would bypass the unknown historical baseline and is not approved.

## Migration lineage findings

The active source contains 37 main-context migration classes and one separate data-protection migration class. Because the target history is empty, EF cannot distinguish already-represented historical schema from genuinely pending migrations.

The historical chain includes unsafe or unverifiable operations, including:

- Dropped ticket columns and tables in historical migration `20260206111909_UpdateTicketSchema`.
- Existing project and task data updates in `20260714210500_AddProjectTaskUpdatedAtAndReportPermission`.
- Permission-row inserts and destructive rollback deletes in historical permission migrations.
- Numerous historical `Down()` operations that drop tables, columns, indexes, or foreign keys.
- Existing cascade-delete relationships in the current target schema.

An empty `__EFMigrationsHistory` table is not evidence that the target is at migration zero. It also cannot prove that historical data transformations were or were not performed.

## EF snapshot and metadata gate

The current `ServiceCoreDbContextModelSnapshot` does not contain the company or append-only history entities. The two latest migration classes also do not have synchronized designer metadata or a synchronized snapshot update.

This creates uncertainty about the exact SQL that EF would generate and prevents safe migration-script generation.

## Execution decision

No SQL migration script was generated because the baseline and snapshot gates failed. No `database update`, manual DDL, fake history insertion, or historical migration replay was attempted.

The only database-side change was creation of the verified backup listed above.

## Required DBA-approved strategy

1. Preserve the verified backup.
2. Establish a complete target-only schema fingerprint under a documented DBA process.
3. Compare every historical `Up()` operation with the actual target schema.
4. Separate schema operations from historical data transformations and treat every unverifiable transformation as non-replayable.
5. Define an evidence-backed baseline without inserting fabricated migration records.
6. Reconcile the EF snapshot and migration designer metadata in source control through a separately reviewed change.
7. Generate an exact SQL script for only verified additive changes.
8. Review the script for `DELETE`, `DROP`, `TRUNCATE`, destructive `UPDATE`, and cascade risks before any future execution.

## Final decisions

| Area | Decision |
|---|---|
| Target verification | **GO** |
| Backup and verification | **GO** |
| Migration baseline | **NO-GO** |
| Latest company migration readiness | **NO-GO** |
| SQL generation | **NOT PERFORMED** |
| Migration application | **NOT PERFORMED** |
| Data preservation | **Preserved; no records changed** |
| Deployment | **NO-GO; none performed** |

