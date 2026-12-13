# Phase 6 – .NET 10 Upgrade Report

**Overall source upgrade status: PASS with remaining package/build risks**

## Changes made

- Upgraded applicable active projects to `net10.0`.
- Set C# language version to `14.0` for ServiceCore.
- Changed ServiceCore roll-forward policy from `LatestMajor` to `LatestPatch` so a .NET 11 runtime is not silently selected.
- Aligned EF Core, ASP.NET Core authentication, Data Protection EF, and Microsoft.Extensions references to stable `10.0.16`.
- Upgraded Microsoft.Data.SqlClient to stable `8.0.0`.
- Aligned Roslyn packages to `5.0.0` because EF Core 10 Design requires the Roslyn 5 Workspaces family.
- Added release-content exclusions so historical deployment packages cannot be copied into new builds.

## Preserved controls

- The only database target remains MP-SERVER / SG_Portal_DB.
- `Encrypt=True` and `TrustServerCertificate=False` remain required.
- No TLS 1.3/TDS 8.0 configuration was introduced.
- Endpoint discovery/fallback and the database synchronization worker remain removed.
- Company isolation was not enabled.
- No migration, snapshot, SQL, or schema file was modified.

The selected stable package lines are supported by the NuGet package records for [EF Core SQL Server 10.0.16](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.SqlServer/10.0.16), [ASP.NET Core Negotiate 10.0.16](https://www.nuget.org/packages/Microsoft.AspNetCore.Authentication.Negotiate/10.0.16), and [Microsoft.Data.SqlClient 8.0.0](https://www.nuget.org/packages/Microsoft.Data.SqlClient).
