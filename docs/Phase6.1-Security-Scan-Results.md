# Phase 6.1 – Security Scan Results

## Decision

**PASS for the active dependency scan.**

The following read-only scans were run after restore:

- `dotnet list ServiceCore/ServiceCore.csproj package --include-transitive --vulnerable --no-restore`
- `dotnet list VacanciesPortal/VacanciesPortal.csproj package --include-transitive --vulnerable --no-restore`
- `dotnet list tools/Phase3.9Inspector/Phase3.9Inspector.csproj package --include-transitive --vulnerable --no-restore`

All three reported no vulnerable packages from the configured sources. No CVE-2026-128145 alert remained.

Post-fix assets resolved:

| Project | Microsoft.Bcl.Cryptography | System.Formats.Cbor | System.Text.Json |
|---|---:|---|---|
| ServiceCore | 10.0.16 | Not resolved | Not resolved |
| Phase3.9Inspector | 10.0.16 | Not resolved | Not resolved |
| VacanciesPortal | Not resolved | Not resolved | Not resolved |

The scan did not inspect or remediate historical deployment artifacts; those remain separate risk items.
