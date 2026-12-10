# Phase 3 — Company Access Control Migration

## Proposed scope

The current source-level additive company structures are intended to include:

- `Companies`
- `CompanyAccessControlStates`
- `CompanyDepartmentMappings`
- `CompanyLocationMappings`
- `UserCompanyMemberships`
- `UserCompanyMembershipEvents`
- `CompanyMappingAudits`
- `CompanyDepartmentMappingHistory`
- `CompanyLocationMappingHistory`
- `ProjectCompanyMappingHistory`
- `RolePermissionHistory`
- Nullable `Projects.CompanyId`

The target currently lacks these objects based on target catalog evidence.

## Safety requirements

- Do not seed companies or assign existing users/projects automatically.
- Use nullable ownership fields initially.
- Use non-cascading foreign keys.
- Preserve all current records and audit history.
- Derive task company ownership from the parent project.
- Keep company isolation disabled.

## Architecture gaps requiring design approval

The requested company-specific module and role access is not fully represented by the current models. Existing permissions are global by role and feature, and no `CompanyModuleAccess` or company-specific role-permission entity is currently defined.

The migration must not invent these relationships during execution. They require an approved model change and a separate migration design.

## Execution status

No migration was created or applied. No company data was assigned. No application enforcement was activated.

**Decision: NO-GO until the baseline and missing access-control model design are approved.**

