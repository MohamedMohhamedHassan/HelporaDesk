# Phase 8 – Build and Test Results

Decision: **PARTIAL / BLOCKED BY LOCAL ARTIFACT CONTAMINATION AND NETWORK**

## Executed

| Check | Result | Notes |
|---|---|---|
| Repository/configuration/static inspection | PASS/PARTIAL | Completed without database or server access. |
| Migration integrity comparison | PASS | Migration paths and snapshot have no working-tree diff; snapshot hash matches HEAD. |
| Phase 5 static security script | FAIL | It scans preserved backup/artifact paths and reports old TLS/endpoints; no source or artifacts were deleted to make it pass. |
| Inspector vulnerability audit | PASS | No vulnerable packages reported with available local/online source state. |
| ServiceCore/VacanciesPortal vulnerability audit | BLOCKED | NuGet vulnerability service index could not be resolved. |
| Restore with `--ignore-failed-sources` | PASS with warning | Local packages restored; vulnerability metadata unavailable. |
| Isolated ServiceCore/VacanciesPortal Release builds | BLOCKED | Existing generated source/output folders are included by the current project item graph, causing duplicate generated attributes. |
| Isolated Inspector Release build | BLOCKED | Duplicate generated assembly attributes from existing/new generated folders. |

## Not executed

- Database connection or metadata query.
- SQL or EF migration.
- Runtime integration test.
- Deployment, file transfer, IIS/server test, or network test.
- Credential rotation or Git history change.

The build failures are evidence of a contaminated local artifact boundary, not evidence that the application source itself is uncompilable. Existing Phase 6.3 clean-build evidence remains historical evidence and was not treated as a fresh Phase 8 pass.
