# Phase 2 – Data Preservation Review

Status: **PASS for preparation controls; BLOCKED for target validation**

## Operations performed

- Read local source, EF model, migration files, and snapshot.
- Searched source/configuration for database and server fallbacks.
- Changed only source fallback behavior so the application no longer assumes a legacy database or legacy file server.
- Created documentation and a disabled review-only SQL draft.

No SQL Server connection was made. No database operation, migration, seed, backup, file transfer, IIS change, or deployment was performed.

## Proposed schema effect

The candidate company scope is additive:

- New company/access-control/history tables.
- A nullable `Projects.CompanyId` column.
- New indexes and foreign keys.

No existing business rows are mapped, updated, replaced, or seeded by the candidate migration source. No migration-history row is fabricated.

## Risks requiring DBA review

- A table may already exist with a different definition.
- A column or index may already exist under a conflicting definition/name.
- Existing data may violate a proposed unique index.
- Existing relationships may use cascade behavior inconsistent with the current model.
- The missing snapshot/designer metadata means EF cannot currently prove the delta.

These risks are why `Phase2-Proposed-SQL.sql` is disabled with `SET NOEXEC ON` and must not be executed.

## Data-preservation acceptance criteria

Before execution, the DBA must capture baseline row counts and verify them after execution. The approved SQL must contain no data-removal or data-overwrite operation, no table/column removal, no identity reset, and no new cascade-delete relationship.

## Phase execution boundary

No SQL Server connection, schema query, backup verification, SQL execution, migration, migration-history write, or data transformation was performed. This phase is source/offline preparation only. The proposed SQL remains blocked by the missing target schema fingerprint and is deliberately guarded with `SET NOEXEC ON`.
