# Phase 4 – Security and Infrastructure Readiness Report

**Assessment date:** 2026-12-11 (Africa/Cairo)  
**Scope:** MP-SERVER / `SG_Portal_DB`, WDC-SERVER, and the application source tree  
**Assessment mode:** Static repository review and documentation review only

## Executive decision

**Status: BLOCKED for production approval.**

The stated platform combination is compatible with the approved current-state design: Windows Server 2022 on both servers and SQL Server 2019 can use TLS 1.2 with mandatory encryption and certificate validation. SQL Server 2019 cannot use TLS 1.3, TDS 8.0, or `Encrypt=Strict`; Microsoft confirms that TLS 1.3 support begins with SQL Server 2022, while SQL Server 2019 supports TLS 1.2 natively. [Microsoft TLS 1.3 support](https://learn.microsoft.com/en-us/sql/relational-databases/security/networking/tls-1-3?view=sql-server-ver17), [Microsoft TLS 1.2 support](https://learn.microsoft.com/en-us/troubleshoot/sql/database-engine/connect/tls-1-2-support-microsoft-sql-server)

The application repository is **not ready** for the mandatory isolation policy. Active code still implements configurable Local/Peer/Cloud endpoint probing and automatic switching. Historical, published, and operational artifacts contain old targets, `TrustServerCertificate=True`, and embedded credentials. These are release-blocking findings even though the checked-in active `ServiceCore/appsettings.json` currently leaves connection values blank.

No database connection, SQL execution, migration, firewall change, certificate installation, IIS change, file transfer, deployment, or infrastructure modification was performed.

## Confirmed environment and compatibility

| Item | Supplied/required value | Assessment |
|---|---|---|
| MP-SERVER OS | Windows Server 2022 | **NOT VERIFIED** – accepted as an administrator-provided fact; no server access was used |
| SQL Server | 2019, build 15.0.2000 RTM | **NOT VERIFIED** – accepted as an administrator-provided fact; Microsoft identifies RTM as 15.0.2000.5 |
| Database | `SG_Portal_DB` | **NOT VERIFIED** – no connection or SQL inspection performed |
| Application server | WDC-SERVER, Windows Server 2022 | **NOT VERIFIED** – accepted as an administrator-provided fact |
| Deployment directory | `\\WDC-SERVER\SG_Portal` | **NOT VERIFIED** – no share access or transfer performed |
| Current TLS design | TLS 1.2, `Encrypt=True`, `TrustServerCertificate=False` | **COMPATIBLE in principle**; implementation and certificate state remain unverified |
| TLS 1.3/TDS 8.0 | Not used on SQL Server 2019 | **PASS** for the stated current environment |

SQL Server 2019 is in extended support through 2029-01-09, but the supplied RTM build is not current. Microsoft’s update history lists substantially newer SQL Server 2019 CU/GDR builds, including 15.0.4510.2 released 2026-11-10. The administrator must identify the applicable servicing branch, review the relevant CU/GDR security fixes, test compatibility, and obtain separate approval before patching. [Microsoft lifecycle](https://learn.microsoft.com/lifecycle/products/sql-server-2019), [Microsoft latest SQL Server updates](https://learn.microsoft.com/en-us/troubleshoot/sql/releases/download-and-install-latest-updates), [SQL Server 2019 release notes](https://learn.microsoft.com/en-us/sql/sql-server/sql-server-version-15-release-notes?view=sql-server-ver16)

## Requirement disposition

| Requirement | Status | Evidence / remaining requirement |
|---|---|---|
| WDC-SERVER is the only authorized application server | **BLOCKED** | Fixed IP and network enforcement were not verified. The application router also allows multiple endpoints. |
| Firewall allows SQL traffic only from WDC-SERVER fixed IP | **NOT VERIFIED** | Network administrator must verify WDC-SERVER’s fixed IP, SQL listener port, routing, inbound/outbound rules, deny rules, and logging. |
| SQL Server access controls enforce the same restriction | **NOT VERIFIED** | DBA must verify the application identity, database user mapping, least-privilege roles, and absence of application `sysadmin` rights. |
| Actual SQL listening port is verified | **NOT VERIFIED** | Obtain SQL Server Configuration Manager/registry/network evidence; do not assume 1433 or any other port. |
| TLS 1.2 is used | **PARTIAL** | Platform supports it, but Schannel, SQL protocol configuration, client negotiation, and live handshake were not tested. Do not disable TLS 1.2. |
| `Encrypt=True` and `TrustServerCertificate=False` | **BLOCKED** | Required values are not evidenced in the active deployment configuration. Published and historical artifacts contain `TrustServerCertificate=True`. |
| Certificate hostname, chain, expiry, EKU, and private-key access | **NOT VERIFIED** | DBA must provide certificate thumbprint/details and prove SQL Server service-account private-key access. Microsoft requires a trusted certificate and appropriate private-key permissions. [Certificate configuration](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/configure-sql-server-encryption) |
| No fallback to old server/database | **BLOCKED** | `DatabaseConnectionRouter` probes and can switch among Local/Peer/Cloud endpoints (`ServiceCore/Services/DatabaseConnectionRouter.cs:18-26,65-103,138-181`). |
| Dedicated least-privilege identity | **NOT VERIFIED** | No live SQL inspection was performed; credentials must be supplied only through protected deployment configuration/secret management. |
| Secrets absent from source, artifacts, and logs | **BLOCKED** | Static review found credential-bearing scripts/configuration and published artifacts. Treat exposed credentials as compromised and rotate them through a separately approved process. Values are intentionally not reproduced here. |
| SQL execution/migrations disabled for Phase 4 | **PARTIAL** | Automatic legacy startup initialization is hard-disabled (`ServiceCore/Program.cs:878`), but executable SQL and schema initialization code remains in the application (`ServiceCore/Program.cs:381-407,611-687`; `ServiceCore/Data/EnterpriseSchemaInitializer.cs:9`). Runtime/deployment review is still required. |
| Existing users, hashes, and records preserved | **NOT VERIFIED** | No database access or migration was performed. Preserve records; verify password-hash formats and migration plans offline before any approved change. |
| ASP.NET password hashing | **PARTIAL** | A password hasher is registered (`ServiceCore/Program.cs`), but legacy verification/upgrade behavior and production data were not tested. |
| Data Protection key storage and recovery | **PARTIAL** | Non-preview mode persists keys through EF Core (`ServiceCore/Program.cs:338-346`), but database protection, ACLs, backup, restore, and recovery evidence are absent. |
| TDE assessment | **NOT VERIFIED** | Confirm SQL edition, encryption state, certificate/key custody, backup separation, restore procedure, and recovery testing. Do not enable TDE in this phase without approval. |
| Always Encrypted assessment | **NOT VERIFIED** | Identify sensitive columns and query requirements; document driver, key store, rotation, recovery, search/filter, backup, and migration impacts. Do not alter columns. |
| Company isolation disabled | **NOT VERIFIED** | No infrastructure or live database inspection was performed; preserve the stated requirement and verify before approval. |
| SQL Server upgrade for TLS 1.3 | **NOT VERIFIED / FUTURE PLAN** | Requires a separate SQL Server 2022-or-later assessment, compatibility test, rollback plan, licensing/edition review, and explicit approval. No upgrade is authorized by this report. |

## Repository findings

1. `ServiceCore/Services/DatabaseConnectionRouter.cs` documents and implements Local → Peer → Cloud probing, endpoint health checks, automatic switching, and a best-effort fallback when no endpoint is reachable. This conflicts directly with “WDC-SERVER only” and “never silently fall back.”
2. `ServiceCore/Program.cs:264-267,314-316` registers that router and resolves a startup connection through it. `ServiceCore/appsettings.json:16-28` retains failover configuration, although its connection values are blank in the checked-in file.
3. The project references `Microsoft.Data.SqlClient` 6.0.1 and EF Core SQL Server 8.0.17 (`ServiceCore/ServiceCore.csproj:29-30,51`). This is sufficient to assess client behavior, but it does not prove certificate trust or server-side TLS configuration.
4. Published/historical files and scripts contain non-compliant connection strings, old database/web targets, `TrustServerCertificate=True`, and embedded usernames/passwords. The project file excludes some historical content from compilation/content, but repository presence and release-package hygiene still require cleanup and secret rotation through approved change control.
5. Data Protection is configured for EF Core persistence in non-preview mode. This is not, by itself, proof of secure key custody: database encryption, backup protection, ACLs, recovery, and separation of duties remain open.

## Required administrator evidence before approval

Obtain and record, without exposing secrets:

- WDC-SERVER fixed IPv4 address, DNS/FQDN, subnet, and ownership confirmation.
- MP-SERVER SQL instance name, resolved FQDN, actual TCP listener port, dynamic/static-port state, and listener binding.
- Firewall rule export from both applicable network layers showing allow-from-WDC-SERVER-only and deny coverage for other application sources.
- SQL Server certificate thumbprint, subject/SAN, issuer chain, EKU, validity dates, revocation status, and proof that the SQL Server service account can read the private key.
- SQL Server Force Encryption/TLS protocol state and a controlled client handshake test using `Encrypt=True;TrustServerCertificate=False` with no bypass.
- Microsoft.Data.SqlClient version selected for release, package lock/build provenance, and an offline test result proving hostname validation against the chosen SQL server name.
- Application login/database user mapping and exact least-privilege permissions for `SG_Portal_DB`; confirm no `sysadmin` or broad server-level rights.
- Secret-store location, access policy, rotation plan, audit trail, and confirmation that secrets are absent from source, artifacts, logs, and deployment shares.
- TDE edition/state and protected certificate/key backup plus restore-test evidence.
- Data Protection key protection, ACLs, backup, rotation, and recovery evidence.
- Password-hash and existing-record preservation evidence from a read-only, separately approved assessment.
- SQL Server 2019 servicing assessment identifying the approved CU/GDR path from RTM and its rollback/test plan.

## Strict stop conditions

This report authorizes no operational change. Stop before any database connection, SQL execution, migration, backup, firewall modification, certificate installation, SQL upgrade, Schannel change, IIS change, file transfer, or deployment. A separate explicit approval is required for each such activity.

## Final readiness decision

**Not ready for deployment.** The infrastructure design is compatible with SQL Server 2019 when implemented as TLS 1.2 with strict certificate validation, but the current repository and unverified server state do not demonstrate the mandatory single-server network boundary, certificate validation, least-privilege identity, no-fallback behavior, secret hygiene, or encryption/key-management controls.

