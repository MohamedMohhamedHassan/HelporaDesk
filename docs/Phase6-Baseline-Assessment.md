# Phase 6 – Baseline Assessment

**Assessment date:** 2026-12-11 (Africa/Cairo)  
**Scope:** source-only .NET upgrade; no database/server access

## Baseline

| Project | Location | Baseline target | Phase 6 target | Scope |
|---|---|---:|---:|---|
| ServiceCore | `ServiceCore/ServiceCore.csproj` | `net8.0` | `net10.0` | In solution; upgraded |
| VacanciesPortal | `VacanciesPortal/VacanciesPortal.csproj` | `net8.0` | `net10.0` | Separate application project; upgraded |
| Phase3.9Inspector | `tools/Phase3.9Inspector/Phase3.9Inspector.csproj` | `net8.0` | `net10.0` | Project-reference tool; upgraded for compatibility |
| Historical/decompiled ServiceCore | `decompiled_src/ServiceCore.csproj` | `net8.0` | unchanged | Evidence-only project; not in solution and not a production source project |

No `global.json`, `Directory.Build.props`, `Directory.Build.targets`, `Directory.Packages.props`, `nuget.config`, CI workflow, or test project was found. The solution file lists only `ServiceCore/ServiceCore.csproj`.

## Tooling baseline

- .NET SDK installed: `10.0.204`.
- .NET 10 runtime installed: `10.0.8`.
- .NET 8 runtime remains installed side-by-side.
- `dotnet --info` reported a local permission error while inspecting Windows services, but still reported SDK/runtime inventory successfully.

## Previous build baseline

Phase 5 recorded the net8 ServiceCore build at 0 errors and 212 warnings. Phase 6 results are recorded in `Phase6-Build-and-Test-Results.md`.

## Baseline decision

**PASS** for SDK availability and baseline capture. **PARTIAL** for repository-wide consistency because historical/decompiled projects and non-solution auxiliary projects have different lifecycle/ownership status.
