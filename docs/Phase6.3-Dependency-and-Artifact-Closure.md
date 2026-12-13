# Phase 6.3 – Dependency and Artifact Closure

## Status

**PASS for active dependencies and fresh local artifacts; BLOCKED overall by historical artifacts.**

Dependency commands:

```text
dotnet list ServiceCore/ServiceCore.csproj package --include-transitive --vulnerable --no-restore
dotnet list VacanciesPortal/VacanciesPortal.csproj package --include-transitive --vulnerable --no-restore
dotnet list tools/Phase3.9Inspector/Phase3.9Inspector.csproj package --include-transitive --vulnerable --no-restore
```

All three reported no vulnerable packages. Microsoft.Bcl.Cryptography remains 10.0.16 where resolved.

Fresh clean artifact root:

`D:\ASU_IT_End\Projects\ServiceCore\phase6.3-output-clean-20261211`

ServiceCore, VacanciesPortal, and the separate offline Inspector output were published locally. The clean root contains 600 files and only three dependency manifests (one per output). The artifact marker scan found no old endpoints, old database names, fixed usernames, or `TrustServerCertificate=True`.

The publish command emitted NU1900 during one local publish because the vulnerability service index was unavailable; explicit vulnerability scans completed separately and were clean. Existing historical `dist*`, `publish*`, `TempPublish*`, `Pub_*`, and `artifacts` directories remain unapproved.
