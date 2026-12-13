# Phase 8 – Application Security Regression Review

Decision: **PARTIAL**

| Control | Result | Evidence/status |
|---|---|---|
| SQL target and TLS | PASS static | ServiceCore `Program.cs:864-873`; VacanciesPortal `Program.cs:35-39`. |
| Endpoint fallback | PASS static for active source | Removed router/worker paths; fail-closed target validation remains. Historical artifacts still contain fallback markers. |
| EnsureCreated/Migrate in normal startup | PASS for active path, with caveat | No reachable automatic migration was found; legacy initialization block remains in `Program.cs:368-844` behind `LegacyStartupDatabaseInitializationEnabled():884` returning false. |
| Demo/default-admin seeding | BLOCKED for closure | Legacy startup block remains in source and includes seed-oriented logic. No database inspection was performed. |
| Password hashing | PARTIAL | ASP.NET PasswordHasher is used; legacy SHA-256 verification/rehash compatibility remains. |
| Authorization default deny | PASS static | Global fallback authorization policy present in `Program.cs:229`. |
| Permission mapping | PARTIAL | Unknown actions fail closed; Admin bypass remains and needs threat-model/runtime tests. |
| Ownership checks | PASS static | Tasks attachment checks at `TasksController:1412-1488`; upload ownership at `Controllers/Api/UploadApiController.cs:384-392`. |
| Antiforgery | PASS static | Multiple state-changing controller actions carry antiforgery attributes. |
| Inspector | PASS static | Offline-only project has no active database dependency. |
| Company isolation | PASS static | No enablement was found in active startup configuration; it remains disabled. |

Runtime/database tests were not performed.
