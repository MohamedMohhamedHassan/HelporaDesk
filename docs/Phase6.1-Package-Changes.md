# Phase 6.1 – Package Changes

## Decision

**PASS for the smallest safe dependency fix.**

## Change

Added one direct package reference in `ServiceCore/ServiceCore.csproj`:

```xml
<PackageReference Include="Microsoft.Bcl.Cryptography" Version="10.0.16" />
```

This is a stable patched version and is a direct override for the transitive dependency introduced by `Microsoft.Data.SqlClient 8.0.0`. The parent package was not changed because the existing SqlClient version remains compatible and the override is sufficient to move the resolved package to the patched version.

## Compatibility review

- .NET 10 target retained for all active projects.
- EF Core and ASP.NET Core remain on the 10.0.16 train.
- Microsoft.Data.SqlClient remains 8.0.0.
- No preview package was added.
- No unrelated package was upgraded.
- No migration, EF snapshot, schema, database, or infrastructure file was changed.

The generated assets now resolve Microsoft.Bcl.Cryptography 10.0.16 in ServiceCore and Phase3.9Inspector; VacanciesPortal has no such package in its graph.
