# Phase 6.2 – Database and Migration Risk

## Status

**PARTIAL / NOT VERIFIED for live database state.** Review was static only.

Verified:

- 73 active migration `.cs` files were found under `ServiceCore/Migrations` and `ServiceCore/Data/Migrations`.
- No migration or snapshot file appears in the current Git diff.
- Phase 6 preservation evidence reports zero changed migration hashes.
- No active `Database.Migrate()`, `MigrateAsync()`, or `EnsureCreated()` call was found in the reachable startup path.
- `LegacyStartupDatabaseInitializationEnabled()` returns false, so the legacy raw SQL/schema/seed block is unreachable during normal startup.
- No fake `__EFMigrationsHistory` record generation was found in the reviewed source.

Static destructive-operation inventory includes historical operations such as `DropColumn`, `DropTable`, `DropIndex`, and `RenameColumn`, notably in `20260206111909_UpdateTicketSchema.cs` and other historical migrations. These are not automatically executed by startup, but require an approved, reviewed migration plan and backup/rollback evidence before any use.

Current EF snapshot/model consistency and actual applied migration state are **NOT VERIFIED** because that would require database access. No SQL, migration, backup, restore, or schema operation was performed.
