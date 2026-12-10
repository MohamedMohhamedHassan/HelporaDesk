# Phase 2.2 Safety Test Plan

The repository currently has no dedicated automated test project. The following tests are prepared for the next test-project setup and do not require a production database.

## Append-only membership tests

- A grant creates one membership event and leaves all prior membership rows unchanged.
- A revoke creates a `Revoked` event and leaves prior grants unchanged.
- Re-activation creates a new `Granted` event.
- An empty selection creates revoke events for effective memberships and never calls `Remove`, `RemoveRange`, or `ExecuteDelete`.
- Effective membership is the latest event per user/company, with the legacy row used only when no event exists.

## Mapping history tests

- Department, location, and project decisions append history rows.
- An explicit unassigned decision remains effective and does not fall back to an older assignment.
- Previous effective values are recorded in `PreviousCompanyId`.
- Suggestions are not persisted as approvals without an explicit admin decision.

## Permission history tests

- Permission revocation appends a `RolePermissionHistory` row.
- Existing `RolePermissions` rows are unchanged.
- The newest history decision wins.
- Missing history falls back to the existing role-permission baseline.
- Admin bypass remains compatible.

## Startup safety tests

- Normal application startup does not call `Database.Migrate()`.
- Legacy startup schema-repair code is disabled.
- Startup does not execute the contract payment deletion or SLA update statements.
- No startup path calls `EnsureDeleted()`.

## Migration source tests

- The two new safe migrations contain no `DELETE`, `DROP`, `TRUNCATE`, or unsafe `UPDATE` statements.
- New history indexes are non-unique for repeated historical events.
- New foreign keys do not use cascade delete.
- `Down()` methods remain non-destructive.
