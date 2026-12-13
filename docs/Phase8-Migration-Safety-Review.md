# Phase 8 – Migration Safety Review

Decision: **BLOCKED for execution**

## Integrity

- Migration files and the model snapshot are unchanged relative to HEAD.
- Snapshot hash: `a6ad941e89781a5afc4b2d0b28d6e6315c916f05`.
- No migration history was manually changed.
- No fake migration history was created.

## Safety findings

| Area | Finding | Decision |
|---|---|---|
| Latest additive migrations | `20261208220000_AddCompanyMappingFoundationSafe` adds a nullable column, tables, and indexes; `Down` is empty. `20261209100000_AddAppendOnlyAccessHistorySafe` adds tables/indexes; `Down` is empty. | Review-only; live uniqueness/FK compatibility still required. |
| Older forward operations | `20260206111909_UpdateTicketSchema` contains forward column drops and a rename. | Must not apply without exact live-schema and data-preservation review. |
| Raw SQL | `20260714210500_AddProjectTaskUpdatedAtAndReportPermission` and `20260726190000_AddAIChatPermission` contain raw SQL operations. | Manual SQL review required. |
| Data updates | At least one migration contains `UpdateData`. | Requires exact affected rows and values before approval. |
| Rollbacks | Historical `Down` methods contain drops. | No automatic rollback is considered data-safe. |

## Gate

No migration may run until the exact target, SQL/migration plan, data impact, irreversibility, validation queries, and rollback/recovery plan are approved for that specific operation. No migration was run.
