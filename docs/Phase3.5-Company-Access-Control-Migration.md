# Phase 3.5 — Company Access Control Migration

## Status

**NOT GENERATED.** Baseline preparation and company permission-model approval have not passed.

## Intended additive scope

Subject to approval and target verification, the migration may include only genuinely missing:

- `Companies`.
- Approved company access state structures.
- Department and location mapping tables.
- User company membership and append-only membership events.
- Company mapping audit/history tables.
- Role permission history and any approved company-scoped role permission table.
- Approved company module access and history tables.
- Nullable `Projects.CompanyId`.

No company records, user memberships, project mappings, role permissions, or module assignments may be seeded or updated by this migration.

## Required validation

- Recheck every object against the target fingerprint.
- Validate all foreign keys before adding them.
- Use non-cascading delete behavior.
- Verify indexes do not conflict.
- Confirm no unrelated model changes enter the migration.
- Generate designer metadata and snapshot only within the approved recovery lineage.

## Execution record

- Migration ID: none.
- Migration file: none.
- SQL script: none.
- Database changes: none.

**Decision: NO-GO.**

