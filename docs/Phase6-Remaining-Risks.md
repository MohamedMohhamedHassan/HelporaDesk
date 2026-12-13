# Phase 6 – Remaining Risks

**Overall decision: BLOCKED**

1. The high-severity transitive `Microsoft.Bcl.Cryptography` 10.0.15 vulnerability must be resolved or formally mitigated.
2. No automated test project exists; `dotnet test` did not provide functional coverage.
3. ServiceCore still has 222 build warnings, including ASP.NET Core 10 obsolescence and many existing nullable/platform warnings.
4. IIS/Hosting Bundle installation and runtime compatibility on WDC-SERVER are unverified.
5. SQL Server 2019 compatibility was assessed offline only; no live connection or certificate validation is authorized.
6. Existing deployment artifacts remain historical evidence and must not be deployed; only a clean reviewed build may be considered.
7. Dependency reviews remain open for Azure.Identity, System.DirectoryServices, and System.Management.Automation.
8. Network isolation, fixed IP, firewall rules, SQL listener port, certificate state, secret-store access, and least-privilege SQL identity remain infrastructure responsibilities.
9. Company isolation remains disabled in this upgrade; no live behavior was tested.

## Requirement disposition

| Requirement | Result |
|---|---|
| Upgrade active application projects to net10.0 | PASS |
| Stable .NET 10/EF Core 10 package alignment | PASS with package-risk blocker |
| Preserve SQL target/TLS settings | PASS by static review |
| Preserve migrations and snapshot | PASS |
| Build in Release | PASS |
| Run available automated tests | NOT RUN / no tests discovered |
| Phase 5 security tests | PASS |
| Package vulnerability audit | BLOCKED |
| Production deployment readiness | BLOCKED |

No deployment, server installation, IIS change, file transfer, database access, SQL execution, or migration was performed.
