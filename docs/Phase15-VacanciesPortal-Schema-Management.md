# Phase 15 – VacanciesPortal Schema Management

## Status: BLOCKED — management mechanism unproven

The source DbContext declares `OpenVacancies` and `VacancyApplications`; `Program.cs` registers it with SQL Server. No migration classes or model snapshot were found in the source project. No `EnsureCreated`, `EnsureDeleted`, or `Database.Migrate` call was found in the inspected VacanciesPortal source.

These facts do not establish Database First or external SQL-script management. There is insufficient evidence to identify the schema owner or project-to-database ownership for `db85912`. Do not generate an Initial Migration or initialize the database. Obtain the owning DBA/provider's schema-management history and compare the existing database schema under separately authorized read-only access.
