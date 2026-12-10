# Phase 2.5 — SG_Portal_DB Schema Fingerprint & Migration Lineage Reconciliation

## Result

**NO-GO — audit blocked before schema inspection.**

This Phase 2.5 run followed the required read-only procedure. No database write, migration, backup, schema change, configuration change, deployment, or source-data inspection was performed.

## Target identity check

The explicit target connection resolved to:

- Database: `SG_Portal_DB`
- SQL Server instance: `MP-SERVER`
- Login: `helporadesk_user`
- Database updateability: `READ_WRITE`
- Database update permission: enabled
- `db_owner`: enabled
- `db_datawriter`: enabled

The connection used read-only application intent, but application intent does not convert a writable SQL login into a verified read-only database identity.

## Blocking issue

Phase 2.5 requires a verified read-only database identity. The supplied login is a database owner and can modify `SG_Portal_DB`.

Under the mandatory Phase 2.5 restrictions, schema catalogs, migration history, row counts, foreign keys, indexes, and business-table metadata were not inspected further. Continuing would violate the audit procedure.

## Additional migration-history clarification

The user confirmed that the original database also has an empty `__EFMigrationsHistory` table. Therefore, neither database can be used as an EF migration-history authority, and the target must not be treated as migration zero.

The empty history requires a schema-evidence baseline process:

1. Fingerprint `SG_Portal_DB` using a verified read-only identity.
2. Compare the actual target schema with every migration `Up()` operation in the application assembly.
3. Separate schema-only operations from historical data transformations, deletes, updates, renames, and relationship rewrites.
4. Mark every unverifiable historical data operation as requiring DBA review; do not replay it.
5. Identify the latest checkpoint for which the schema has complete evidence and no unsafe data operation needs replay.
6. Review the two additive company/history migrations independently against that checkpoint.
7. Generate and apply no migration until the DBA approves the evidence-backed baseline and an exact non-destructive SQL script.

An empty migration-history table is not evidence that any historical migration is pending or that the database is at migration zero.

## Required action

Provide a dedicated SQL Server login or user that has only the permissions required for metadata and read-only inspection of `SG_Portal_DB`, such as:

- `CONNECT`
- `VIEW DEFINITION`
- `SELECT` on required system/catalog views and approved row-count metadata

It must not be a member of:

- `db_owner`
- `db_datawriter`
- `db_ddladmin`
- Any role granting `INSERT`, `UPDATE`, `DELETE`, `ALTER`, `CREATE`, `DROP`, or migration execution rights

After a verified read-only identity is supplied, rerun Phase 2.5 to produce the complete schema fingerprint and migration-lineage reconciliation.

Until then, the latest safe migration checkpoint cannot be established from the available evidence.

## Decisions

| Area | Decision |
|---|---|
| SG_Portal_DB schema reconciliation | **NO-GO — blocked** |
| Historical migration baseline | **NO-GO — not inspected** |
| Latest company migration readiness | **NO-GO — not inspected** |
| Production deployment | **NO-GO** |

## Preservation confirmation

- No records were read beyond the connection-permission identity check.
- No records were inserted, updated, deleted, or overwritten.
- No tables, columns, constraints, indexes, or migration-history records were changed.
- No migration or SQL script was generated or applied.
- No deployment or application configuration change occurred.

