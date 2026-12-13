# Phase 2 – Migration Plan

Status: **BLOCKED pending target read-only schema evidence**

## Principles

1. Use only `MP-SERVER / SG_Portal_DB`.
2. Do not connect to an old database or use an old connection string.
3. Keep historical migrations unchanged.
4. Do not replay the historical chain while its baseline is unproven.
5. Do not fabricate `__EFMigrationsHistory` records.
6. Keep company isolation disabled during schema preparation.
7. Use additive, non-destructive changes only.

## Required next assessment

After explicit read-only authorization, capture a schema fingerprint from `SG_Portal_DB` only:

- `DB_NAME()` and server identity.
- Tables, columns, nullability, types, primary keys, indexes, and foreign keys.
- `__EFMigrationsHistory` contents without changing it.
- Existing row counts for Users, Roles, RolePermissions, Projects, ProjectTasks, Departments, Locations, Contracts, ContractPayments, Attachments, and audit tables.
- Whether any company objects already exist under another name.

The result must be saved as evidence before any SQL is generated for execution.

## Baseline decision tree

- If the target schema is provably equivalent to a known snapshot, establish the supported EF baseline without inserting fabricated history and generate only the missing additive migration.
- If the target schema is not equivalent, create a dedicated reconciliation migration or DBA-reviewed additive script based on the exact fingerprint.
- If an object is partially present or has conflicting definitions, stop and resolve it manually; do not drop or overwrite it.
- If historical data migrations cannot be proven, document that uncertainty separately from schema recognition.

## Candidate additive scope

The offline candidate scope is the two latest company migration files, subject to object-level verification:

- `Projects.CompanyId` as nullable.
- Company master and access-state tables.
- Department/location mapping tables.
- User membership and append-only mapping/audit history tables.
- Required indexes and foreign keys with `NO ACTION` delete behavior.

This is a plan, not an approval to apply the two historical migration files. The missing designer metadata and stale snapshot must be reconciled before EF tooling is used.

## Preconditions for execution approval

- DBA-approved target-only schema fingerprint.
- Verified backup and recovery test for `SG_Portal_DB`.
- Reconciled model snapshot and designer metadata.
- Generated SQL reviewed line by line.
- No destructive or data-transforming operation in the approved script.
- Explicit approval to execute the exact reviewed SQL.

## Rollback limitation

Because the non-destructive policy prohibits dropping newly created schema objects that may contain data, rollback is restore-based only. A backup must be taken before execution, and any rollback plan must preserve records created after the migration.
