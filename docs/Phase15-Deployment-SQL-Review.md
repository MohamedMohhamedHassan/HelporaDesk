# Phase 15 – Deployment SQL Review

## Status: BLOCKED — no scripts generated or executed

No script can correctly represent pending migrations until actual target migration history and schema are inspected. ServiceCore has historical Up() operations that drop columns, rename columns, alter types, and run SQL that changes Project/Task timestamps and inserts RolePermissions. Their applicability and row-level impact are unknown. Exact pending SQL was therefore not generated.

VacanciesPortal has no local migrations/snapshot and its source connection identity does not match the requested target. No SQL was generated for it.

No SQL operation, database connection, or migration was executed. There are no deployment scripts to approve in this phase.
