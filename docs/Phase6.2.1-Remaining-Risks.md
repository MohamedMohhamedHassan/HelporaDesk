# Phase 6.2.1 – Remaining Risks

## Status

**PARTIAL.** The Inspector blocker is remediated, but production readiness remains blocked by separate operational and historical-artifact risks.

1. Credentials previously exposed in the legacy VacanciesPortal configuration must be rotated under a separate approved change. This phase did not rotate them.
2. Historical artifacts and scripts still contain old endpoints, credential references, or permissive TLS settings. They remain preserved for review and must not be deployed.
3. Firewall scope, SQL certificate validation, SQL permissions, backups, DR, monitoring, and server hardening remain unverified.
4. Runtime and integration security behavior remains untested because no database or server access was permitted.
5. The Inspector's old live-reconciliation capability is intentionally removed; future database reconciliation requires a separately approved, independently governed tool.

Production deployment remains blocked pending a fresh Phase 6.2 production-readiness review and explicit approval.
