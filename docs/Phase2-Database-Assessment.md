# Phase 2 – Database Compatibility Assessment

Status: **PARTIAL / BLOCKED for database compatibility**

## Approved scope

- SQL Server: `MP-SERVER`
- Database: `SG_Portal_DB`
- Web server: `WDC-SERVER`
- Deployment directory: `\\WDC-SERVER\\SG_Portal`

No connection was made to SQL Server during this phase. No SQL was executed and no database schema or data was changed.

## Source identity and difference from a clean repository

The inspected checkout is:

- Branch: `feature/feature-update`
- HEAD: `1973f30b835ffc4d4e43e2c4f2f2449d197219dc`
- Remote: `https://github.com/MohamedMohhamedHassan/HelporaDesk.git`

The working tree is not clean. It contains uncommitted security/dashboard edits and many untracked deployment, publish, SQL, and diagnostic artifacts. The GitHub remote was not fetched during this phase, so equivalence with the remote repository is **not proven**. Only the actual local `ServiceCore` source was used for this assessment.

## EF Core inventory

- DbContext: `ServiceCore/Data/ServiceCoreDbContext.cs`
- EF provider: SQL Server, EF Core 8
- Application migrations: `ServiceCore/Migrations`
- Separate historical migration folder: `ServiceCore/Data/Migrations`
- Model snapshot: `ServiceCore/Migrations/ServiceCoreDbContextModelSnapshot.cs`
- The project also contains `Data/Migrations/20260808163136_AddDataProtectionKeys`; its namespace is different from the main migration folder and must be reconciled before any migration command is considered.

The current DbContext includes `Company`, `CompanyAccessControlState`, mapping, membership, append-only history, `RolePermissionHistory`, and `Project.CompanyId` entities/configuration.

The active model snapshot contains no `Company` model entries (`SNAPSHOT_COMPANY_LINES=0`). It does contain the older `Projects` model without the company relationship. This is a model/snapshot mismatch.

The latest company migration files are:

- `20261208220000_AddCompanyMappingFoundationSafe`
- `20261209100000_AddAppendOnlyAccessHistorySafe`

Neither latest migration has a corresponding `.Designer.cs` file in the local tree. Their `Down` methods are empty, but the migrations are not sufficient evidence that the target database has the objects or that the snapshot is synchronized.

## Required company schema identified offline

The current model and latest migration files describe the following additive objects:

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
- nullable `Projects.CompanyId`
- indexes and non-cascading foreign keys described in the migration source

No existing company master data or membership data is seeded by these migration files.

## Migration safety findings

The historical migration chain is not safe to replay blindly. The local migration tree contains `DropTable`, `DropColumn`, raw SQL, data-removal statements, and cascade-delete relationships. For example, the `20260714210500` and `20260726190000` migrations contain raw SQL that removes permission rows. Earlier migrations also contain destructive `Down` operations.

The target schema was not fingerprinted because target read-only access was not separately authorized in this phase. Therefore the following are unknown:

- Whether `SG_Portal_DB` already contains any company tables or partial objects.
- Whether `Projects.CompanyId` already exists.
- Whether current target indexes or foreign keys conflict with the proposed names.
- Whether the target migration history is empty, incomplete, or contains an unrelated lineage.
- Whether existing data would violate the proposed unique indexes.

## Conclusion

The database compatibility assessment cannot be marked PASS without a separately authorized, read-only schema inventory against `MP-SERVER / SG_Portal_DB`. No migration, SQL script, migration-history update, or deployment is authorized by this report.

## Phase verification evidence

- Reviewed source paths contain no tracked references to the old database/server names or legacy file-server hosts.
- `ServiceCore/Program.cs` now resolves only the configured `DefaultConnection`; it has no legacy database fallback.
- `ConnectionFailover:Enabled` is false in the reviewed base configuration and the connection strings are blank placeholders for secure host configuration.
- The legacy `ExecuteSqlRaw` startup block remains present for historical compatibility but is guarded by `LegacyStartupDatabaseInitializationEnabled() => false`; it was not executed. It must remain disabled until separately reviewed.
- No database connection, `DB_NAME()` query, SQL execution, migration, or data write was performed.
