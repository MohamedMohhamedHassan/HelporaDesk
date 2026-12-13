# Phase 6.2 – Build and Test Results

## Status

**PARTIAL.** Build and static checks pass; runtime and integration readiness is not established.

Commands and results:

| Check | Result |
|---|---|
| `dotnet build ServiceCore/ServiceCore.csproj -c Release --no-restore -p:UseAppHost=false` | PASS; 0 errors, 221 warnings |
| `dotnet build VacanciesPortal/VacanciesPortal.csproj -c Release --no-restore -p:UseAppHost=false` | PASS; 0 errors, 0 warnings |
| `dotnet build tools/Phase3.9Inspector/Phase3.9Inspector.csproj -c Release --no-restore -p:UseAppHost=false` | PASS; 0 errors, 11 warnings |
| `dotnet test ServiceCore.slnx -c Release --no-restore --no-build -v:minimal` | Exit 0; no test projects/tests discovered |
| `tests/Phase5SecurityTests.ps1` | PASS; static source/configuration checks |

The warnings include NU1510 and existing compiler/analyzer warnings. No runtime, integration, database, network, IIS, or server test was run.

Required separate implementation phase: add real authentication/authorization, antiforgery, upload/download, monitoring, enrollment, deactivation, and database-failure integration tests without weakening authorization.
