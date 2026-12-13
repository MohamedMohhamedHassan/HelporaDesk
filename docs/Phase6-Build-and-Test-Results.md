# Phase 6 – Build and Test Results

| Check | Result | Evidence |
|---|---|---|
| .NET SDK prerequisite | PASS | SDK `10.0.204` installed; .NET 10 runtime `10.0.8` installed |
| NuGet restore | PASS with warnings | Stable packages restored; NU1510 and NU1903 recorded |
| ServiceCore Release build | PASS | 0 errors, 222 warnings |
| VacanciesPortal Release build | PASS | 0 errors, 0 warnings |
| Phase3.9Inspector Release build | PASS | 0 errors, 13 warnings |
| Solution `dotnet test` | NOT RUN / NO TESTS | Exit code 0, but no test project/tests were discovered |
| Phase 5 static security tests | PASS | Existing `tests/Phase5SecurityTests.ps1` passed |
| Clean Release publish scan | PASS | 0 prohibited endpoint/security marker files; no historical deployment package directories copied. `wwwroot` third-party `dist` folders are not deployment artifacts. |
| Vulnerability audit | BLOCKED | High-severity transitive `Microsoft.Bcl.Cryptography` 10.0.15 |

## Warning comparison

Phase 5 baseline: 212 warnings. Phase 6 ServiceCore build: 222 warnings, an increase of 10. New notable warnings include `ASPDEPR005` for `KnownNetworks`, NU1510 framework-reference pruning warnings, and NU1903 vulnerability reporting. Existing nullable/platform/Razor warnings remain and require separate cleanup.

No database connection, SQL execution, EF migration, schema generation, or server operation was performed.
