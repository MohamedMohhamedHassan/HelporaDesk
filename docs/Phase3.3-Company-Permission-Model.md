# Phase 3.3 — Company Permission Model

## Proposed hierarchy

Legal/company-level records:

- SG Group
- Biovita
- Cairo Face

Organizational units should be represented separately:

- SG Group: Opal, Aljamal, SG Operations.
- Biovita: Igenetx, TIAA.
- Cairo Face: Cairo Face operations.

The units must not be silently converted into separate legal companies.

## Required additional model design

The current model has global `RolePermission` and `RolePermissionHistory`, but no company-specific role permission or module-access entity. The approved design should add, subject to review:

### CompanyRolePermission

- Company ID.
- Role identifier/name using the existing role system.
- Permission/feature key using existing permission identifiers where possible.
- Allowed state and active state.
- Created/updated audit metadata.
- Unique company/role/permission key.
- Append-only change history.

### CompanyModuleAccess

- Company ID.
- Module key.
- Enabled state.
- Audit actor and timestamps.
- Unique company/module key.
- Append-only change history where required.

### Company access state

The current singleton `CompanyAccessControlState` should not be used as the only per-company module configuration. A global activation state and per-company module configuration should be separate if both are required.

## Resolution rules

1. Authentication is required.
2. Company membership is required for company data.
3. A disabled company module denies access regardless of role permission.
4. Company-specific permission is evaluated for the selected company.
5. Global permissions remain compatible but do not bypass company data isolation.
6. Admin role bypass remains separate from company ownership validation.
7. A user may have multiple explicit company memberships without receiving access to other companies.

## Resource ownership

Projects receive nullable `CompanyId` initially. Tasks derive company ownership from their parent project. Attachments, reports, exports, APIs, and SignalR operations must validate ownership through the parent resource in a later authorization phase.

Existing users and projects must not be automatically assigned to companies by migration.

## Approval status

This is a proposed model, not an approved design. CompanyRolePermission and CompanyModuleAccess are not currently implemented in the source model.

**NO-GO for company migration generation until the design is approved and the model is updated consistently.**

