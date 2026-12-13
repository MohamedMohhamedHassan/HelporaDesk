# Phase 6 – Package Compatibility

| Package family | Baseline | Selected | Result |
|---|---:|---:|---|
| ASP.NET Core JwtBearer | 8.0.17 | 10.0.16 | PASS – restored/build succeeded |
| ASP.NET Core Negotiate | 8.0.17 | 10.0.16 | PASS – restored/build succeeded |
| Data Protection EF Core | 8.0.11 | 10.0.16 | PASS – restored/build succeeded |
| EF Core SQL Server/Design/Tools | 8.0.17 | 10.0.16 | PASS – restored/build succeeded |
| Microsoft.Extensions direct references | 10.0.0 | 10.0.16 | PASS – build succeeded; NU1510 says several are likely framework-provided and should be reviewed for removal |
| Microsoft.Data.SqlClient | 6.0.1 | 8.0.0 | PASS – restored/build succeeded; no live SQL test performed |
| Roslyn direct references | 4.9.2 | 5.0.0 | PASS – required to resolve EF Core 10 Design dependency conflict |
| Azure.Identity | 1.13.2 | unchanged | NEEDS REVIEW – unrelated upgrade; not blindly changed |
| System.DirectoryServices family | 8.x | unchanged | NEEDS REVIEW – build-compatible in this run; package lifecycle/security review remains |
| System.Management.Automation | 7.4.6 | unchanged | NEEDS REVIEW – build-compatible in this run; not changed without separate justification |

## Vulnerability audit

`dotnet list package --vulnerable --include-transitive` reported:

- `Microsoft.Bcl.Cryptography` 10.0.15, **High**, advisory `GHSA-jhxf-6qff-p2jg`.

This is a release blocker until an approved compatible package update or documented mitigation is selected. No vulnerability was suppressed.
