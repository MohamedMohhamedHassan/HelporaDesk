# Phase 3.9 — Automated Reconciliation Summary

## Target

- Server: `MP-SERVER`
- Database: `SG_Portal_DB`
- Generated: `2026-12-09T16:30:19.0166742+00:00`

## Coverage

- Database tables: `88`
- Database columns: `716`
- Database key rows: `94`
- Database foreign-key column rows: `137`
- Database index-column rows: `251`
- Active EF entities: `96`
- Snapshot entities: `80`

## Table-set statuses

### Database versus active EF

- MATCH: `85`
- DATABASE_ONLY: `3`
- EF_ONLY: `11`

### Database versus snapshot

- MATCH: `80`
- DATABASE_ONLY: `8`
- EF_ONLY: `0`

## Company exclusion

Known company-related EF-only candidates: `dbo.Companies, dbo.CompanyAccessControlStates, dbo.CompanyDepartmentMappings, dbo.CompanyDepartmentMappingHistory, dbo.CompanyLocationMappings, dbo.CompanyLocationMappingHistory, dbo.CompanyMappingAudits, dbo.Projects, dbo.ProjectCompanyMappingHistory, dbo.RolePermissionHistory, dbo.UserCompanyMemberships, dbo.UserCompanyMembershipEvents`.

`Projects.CompanyId` is classified separately as an active-model EF-only property because the target column is absent.

## Limitations

The exports contain complete catalog rows and active/snapshot entity metadata. This summary does not claim a PASS for every property facet, ordered relationship, conversion, or index facet until a full normalized facet comparison is reviewed. Any unresolved facet remains `NOT_VERIFIABLE` for recovery purposes.

## Decision

**INCOMPLETE** — this phase does not authorize a baseline or migration.