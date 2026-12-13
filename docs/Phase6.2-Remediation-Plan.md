# Phase 6.2 – Remediation Plan

## Priority 0 – release blocker

1. Under separate approval, remove or redesign `tools/Phase3.9Inspector/Program.cs` so it cannot use `TrustServerCertificate=True`, embedded identity values, or an unapproved execution path. If retained, require secure secret injection, strict certificate validation, and explicit operator confirmation before any future use.
2. Ensure the Inspector is excluded from production deployment and release packaging until remediated.
3. Preserve and separately review all historical artifacts; do not delete them as a substitute for credential rotation.
4. Treat any credentials present in historical artifacts as compromised and execute the existing credential-rotation plan through an approved operational change.

## Priority 1 – test and application assurance

1. Add a real test project and integration tests for authentication, authorization, Admin bypass, unmapped-action fail-closed behavior, antiforgery, IDOR, attachment access, monitoring/enrollment endpoints, and user deactivation.
2. Review the legacy password verifier and AD/local authentication interaction.
3. Remove or isolate unreachable legacy raw SQL/schema/seed code after migration governance review.
4. Review NU1510 package-reference warnings and maintain the 10.0.16 dependency train.

## Priority 2 – separately approved infrastructure gate

Verify WDC-SERVER source IP, SQL port, firewall rules, certificate chain/hostname, least-privilege identity, TDE/key recovery, Data Protection key storage, backup/restore, DR/rollback, monitoring, and server hardening. No such work was performed in Phase 6.2.
