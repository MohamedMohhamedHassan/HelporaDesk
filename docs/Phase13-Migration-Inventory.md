# Phase 13 – Migration Inventory

## Decision: BLOCKED for database inspection and deployment

No database connections were made. Consequently, applied migration IDs and pending counts cannot be known.

### ServiceCore

- DbContext: `ServiceCore.Data.ServiceCoreDbContext`.
- Migration files: `ServiceCore/Migrations` (37 migration classes found offline).
- Latest local migration: `20261209100000_AddAppendOnlyAccessHistorySafe`.
- Model snapshot: `ServiceCore/Migrations/ServiceCoreDbContextModelSnapshot.cs`.
- Migrations assembly: ServiceCore assembly (migration classes are compiled into the web project).
- Connection source: `ServiceCore/appsettings.json` plus environment configuration; production validator pins `192.168.1.164 / SG_Portal_DB` and requires strict TLS.
- Applied migration and pending count: NOT VERIFIED; no connection authorized by this phase.

### VacanciesPortal

- DbContext: `VacanciesPortal.Data.VacanciesDbContext`.
- Local migration classes: none found under the source project.
- Model snapshot: none found.
- Connection source: `VacanciesPortal/appsettings.json` plus environment configuration; validator pins `db85912.public.databaseasp.net / db85912` and requires strict TLS.
- Applied migration and pending count: NOT VERIFIED; no connection authorized by this phase.

The two targets and contexts are independent. No migration was generated, applied, or cross-connected.
