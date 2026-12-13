# Phase 8 – Non-Destructive Database Change Plan

Decision: **NOT READY FOR EXECUTION**

No business change request or exact missing-table/column list was supplied. Therefore no executable SQL script or new migration is proposed. Inventing schema changes would risk changing existing business data.

## Safe review workflow

1. Obtain the exact requested business change and affected entities.
2. Compare the requested structure with the live SG_Portal_DB schema using approved read-only metadata queries.
3. Review migration history and current model snapshot.
4. Prefer additive nullable columns, new tables, indexes, and constraints that are validated before enforcement.
5. Define a non-destructive backfill only when the owner specifies the source and default semantics.
6. Test the migration against a restored, representative copy without using production data as a test reset.
7. Present the exact SQL/migration, validation queries, rollback plan, and data-impact statement for explicit approval.

## Change template for future approval

| Field | Required content |
|---|---|
| Database/schema | `SG_Portal_DB` and exact schema name |
| Existing object | Table/column/index/constraint verified from live metadata |
| Proposed object | Exact additive definition |
| Existing-record impact | Preserve all rows; state null/default/backfill behavior |
| Backfill | Owner-approved deterministic update, or none |
| Reversibility | Only if rollback preserves data; otherwise STOP |
| Validation | Pre/post row-count, nullability, uniqueness, FK, and application checks |
| Approval | Explicit approval for the specific operation |

No assumptions were made about the live schema. No SQL was executed.
