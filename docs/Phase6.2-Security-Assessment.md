# Phase 6.2 – Security Assessment

## Status

**BLOCKED.** Static review only; no application was started and no database or server was contacted.

## Findings

| Location | Finding | Status | Severity | Recommendation |
|---|---|---|---|---|
| `tools/Phase3.9Inspector/Program.cs:16-31` | Executable inspection utility uses a fixed database username and `TrustServerCertificate=True`; it also opens SQL connections and executes SQL when invoked. | FAIL / BLOCKED | Critical | Remove the utility from the production-approved source/artifact set or revise it under separate approval to use approved secret injection and strict certificate validation. |
| `ServiceCore/Program.cs:368-844` | Legacy schema/seed SQL block remains in source but is guarded by `LegacyStartupDatabaseInitializationEnabled() => false`. | PASS for startup gate; REVIEW for residual code | High | Remove or isolate the legacy block in a separately approved cleanup phase; retain the false fail-closed gate until then. |
| `ServiceCore/Program.cs:229-231` | Global fallback authorization policy requires authentication. | VERIFIED | — | Add runtime authorization tests in a separate test phase. |
| `ServiceCore/Services/PermissionFilter.cs` | Unknown mapped actions fail closed; Admin role bypasses the permission lookup. | VERIFIED statically / NOT runtime verified | High | Explicitly approve and test the global Admin bypass and mapping coverage. |
| `ServiceCore/Filters/MvcAntiforgeryFilter.cs` and controller attributes | MVC antiforgery filter and many explicit validation attributes are present. | VERIFIED statically / NOT runtime verified | Medium | Add integration coverage for all state-changing endpoints. |
| `ServiceCore/Controllers/AccountController.cs:180-230` | AD authentication and local password authentication coexist by design; legacy SHA-256 verification can upgrade hashes. | VERIFIED statically / NOT runtime verified | High | Review the legacy verifier and add authentication regression tests before approval. |

No `/UsersManager/Access/{id}` endpoint was found in the source search. Attachment authorization checks were found in `TasksController`, but runtime IDOR behavior was not tested.

## Test coverage gaps

The solution test command exited successfully but discovered no test projects/tests. Authentication, authorization, admin bypass, antiforgery, IDOR, uploads/downloads, monitoring, enrollment, and deactivation therefore remain runtime-unverified.
