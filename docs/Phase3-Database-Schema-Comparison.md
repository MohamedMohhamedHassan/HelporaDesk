# Phase 3 — Database Schema Comparison

## Scope

Comparison uses only target evidence for `MP-SERVER.SG_Portal_DB`. The old database was not accessed during Phase 3.

## Verified target inventory

- 88 user tables.
- Approximately 190,770 aggregate rows.
- 88 key constraints.
- 137 foreign keys.
- 74 foreign keys with non-`NO_ACTION` delete behavior.
- `__EFMigrationsHistory`: present, zero rows.

Critical aggregate counts recorded from the target:

| Table | Rows |
|---|---:|
| Users | 81 |
| Projects | 23 |
| ProjectTasks | 249 |
| Tickets | 8 |
| Contracts | 10 |
| ContractPayments | 10 |
| RolePermissions | 1,857 |
| Departments | 25 |
| Locations | 7 |

## Model-to-database comparison

| Object | EF model | Actual target | Status | Required action |
|---|---|---|---|---|
| Existing business tables | Defined | Present | Aggregate match only | Complete column/constraint fingerprint |
| `Companies` | Defined | Missing | Missing in database | Add only after baseline approval |
| `CompanyAccessControlStates` | Defined | Missing | Missing in database | Review singleton versus per-company design |
| `CompanyDepartmentMappings` | Defined | Missing | Missing in database | Add after baseline approval |
| `CompanyLocationMappings` | Defined | Missing | Missing in database | Add after baseline approval |
| `UserCompanyMemberships` | Defined | Missing | Missing in database | Add after baseline approval |
| `CompanyMappingAudits` | Defined | Missing | Missing in database | Add after baseline approval |
| `UserCompanyMembershipEvents` | Defined | Missing | Missing in database | Add after baseline approval |
| `CompanyDepartmentMappingHistory` | Defined | Missing | Missing in database | Add after baseline approval |
| `CompanyLocationMappingHistory` | Defined | Missing | Missing in database | Add after baseline approval |
| `ProjectCompanyMappingHistory` | Defined | Missing | Missing in database | Add after baseline approval |
| `RolePermissionHistory` | Defined | Missing | Missing in database | Add after baseline approval |
| `Projects.CompanyId` | Nullable in EF model | Missing | Missing in database | Add nullable column only |
| Company-specific role permissions | Not defined | Missing | Model gap | Design before migration |
| Company module access | Not defined | Missing | Model gap | Design before migration |

## Comparison limitation

The available evidence establishes table presence, aggregate counts, and the listed missing company objects. A complete column/type/default/identity/index/foreign-key comparison has not been completed. Therefore schema equivalence is not proven.

**Decision: NO-GO for baseline creation.**

