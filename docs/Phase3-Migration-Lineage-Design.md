# Phase 3 — Migration Lineage Design

## Status

**Design prepared; implementation and database execution not authorized.**

No historical migration files were changed. No old database was accessed. No database write or deployment occurred.

## Verified facts

- Target is `SG_Portal_DB` on `MP-SERVER`.
- `__EFMigrationsHistory` exists but contains zero rows.
- The target is populated and contains 88 user tables.
- Historical migrations include destructive schema operations and data transformations.
- The current snapshot does not contain the company/access-control entities or `Projects.CompanyId`.
- The target is protected by the verified Phase 2.6 backup.

## Proposed independent lineage

Use a dedicated recovery `DbContext`/migration assembly for `SG_Portal_DB` with:

1. A baseline snapshot representing the verified existing schema.
2. A formally approved baseline migration used only for lineage recognition.
3. A separate history table or explicitly approved history namespace.
4. Historical migrations excluded from the executable migration path for this copied database.
5. A later additive company migration generated from the approved baseline.

The baseline must not claim historical data migrations were completed. It must not be a list of manually inserted historical migration IDs.

## Open design gaps

The current model has global `RolePermission` records and `RolePermissionHistory`; it does not yet define company-specific role permissions or a `CompanyModuleAccess` model. `CompanyAccessControlState` is currently a singleton state model rather than a per-company module configuration.

These gaps must be resolved in the model design before claiming that the full company access-control architecture is ready.

## Required approval gates

- Complete target schema fingerprint and column-level comparison.
- Approve the dedicated context/assembly and history-table design.
- Approve the baseline snapshot and migration identity.
- Approve additive company schema scope.
- Review generated SQL before any execution.

**Recommendation: NO-GO for implementation and database execution until these gates pass.**

