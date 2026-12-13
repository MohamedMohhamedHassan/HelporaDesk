# Phase 6.1 – Remaining Risks and Final Decision

## Overall decision

**PARTIAL.** The CVE dependency remediation and local verification pass. Production deployment remains **BLOCKED** pending separate approval of all infrastructure and release gates.

## Requirement decisions

| Requirement | Decision | Evidence / limitation |
|---|---|---|
| Identify exact introducing dependency | PASS | Microsoft.Data.SqlClient 8.0.0 introduced 10.0.15. |
| Resolve Bcl.Cryptography to 10.0.16 or later | PASS | Active assets and new manifests resolve 10.0.16. |
| No affected Cbor/Json package remains | PASS | Neither package was resolved in active assets or new manifests. |
| No vulnerability alert remains | PASS | All three post-fix dotnet vulnerability scans were clean. |
| Release builds pass | PASS | All three active projects built successfully. |
| Phase 5 static tests pass | PASS | Direct invocation passed. |
| Migration hashes remain unchanged | PASS | 73 files checked; no changes. |
| Database target/TLS settings unchanged | PASS (static scope) | No Phase 6.1 change was made; live infrastructure validation was not performed. |
| Historical artifacts remediated | NOT RUN | Preserved; no deletion, rewrite, or deployment was authorized. |
| Network isolation verified | NOT RUN | Source tests cannot verify firewall or SQL access controls. |
| Certificate, SQL servicing, TDE, Always Encrypted, and key storage | NOT RUN | Infrastructure work is explicitly out of scope. |
| Production deployment | BLOCKED | Requires separate approval and infrastructure gates. |

## Residual risks

1. Historical artifacts may contain vulnerable dependencies, old endpoints, or exposed secrets; deleting a file or rebuilding a new artifact does not revoke exposed credentials.
2. No live SQL connection, certificate validation, firewall validation, or server configuration check was performed.
3. The solution test command found no test projects/tests; the passing Phase 5 suite is static only.
4. NU1510 warnings for explicit Microsoft.Extensions package references remain for later cleanup review.
5. No credential rotation, Git-history rewrite, artifact deletion, file transfer, IIS change, or deployment was performed.
