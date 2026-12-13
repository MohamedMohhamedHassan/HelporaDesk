# Phase 7 – Application Security Regression Review

Decision: **PARTIAL**; production remains **BLOCKED**.

| Finding/control | Severity | Location | Decision |
|---|---|---|---|
| Legacy startup schema/seed block remains in source, including raw SQL and demo-style seeding | High | `ServiceCore/Program.cs:368-844`; gate at `:884` | BLOCKED for release review. The gate currently returns false, but source removal or separately approved retirement and runtime proof are still required. |
| Monitoring ping can enroll an unknown agent when the enrollment key is accepted; runtime behavior was not tested | High | `ServiceCore/Controllers/MonitoringApiController.cs:123-215` | Needs review and runtime authorization test. |
| Admin role receives global permission bypass | High | `ServiceCore/Services/PermissionFilter.cs:30-31`; `ServiceCore/Services/PermissionService.cs:31-32` | Intentional policy may be valid, but requires explicit threat-model and runtime tests. |
| Legacy SHA-256 password verification remains as a compatibility path | Medium | `ServiceCore/Controllers/AccountController.cs:224-227`; `Services/LegacyPasswordVerifier.cs` | Requires migration/disablement plan and account coverage evidence. |
| Temporary password is generated for created users | Medium | `ServiceCore/Controllers/OrgChartController.cs:288-289` | Review delivery, disclosure, expiry, and reset workflow. |
| Hardcoded system-admin email marker | Low/Medium | `ServiceCore/Controllers/OrgChartController.cs:66-70` | Review against role/claim-based authorization. No default password was reported. |
| Global authenticated fallback policy and JWT key validation | PASS (static) | `ServiceCore/Program.cs:212-229` | Static control present; runtime proof not performed. |
| Unknown permission/action mapping fails closed | PASS (static) | `ServiceCore/Services/PermissionFilter.cs` | Static control present. |
| Attachment/task/project ownership checks | PASS (static) | `TasksController:1412-1488`; `Controllers/Api/UploadApiController.cs:384-392`; `ProjectsController` access helpers | Static checks observed; runtime authorization tests not performed. |
| Antiforgery/overposting protections | PARTIAL | Controllers and request models | Static review only; full route matrix not executed. |
| Legacy `UsersManager/Access/{id}` bypass | NOT FOUND in inspected source | Repository search | Not evidence of runtime absence; add regression test. |

## Default-admin and migration assessment

No hardcoded default administrator password was found in the inspected source. However, the legacy startup initialization/seed block remains in the source tree, so the “no startup demo seeding” gate is not closed. No database inspection was performed.

## Test boundary

No database, SQL, migration, deployment, server, or runtime integration operation was performed. Existing Phase 6.3 static/build evidence was not re-run in this phase to avoid overwriting existing build artifacts.
