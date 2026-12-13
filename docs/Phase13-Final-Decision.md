# Phase 13 – Final Decision

## Overall status: BLOCKED

The Phase 13 document authorizes the objective but also requires per-target preflight, verified backups, exact SQL review, and stopping when any gate fails. No database connection or SQL execution was performed.

| Target | Result | Main blockers |
|---|---|---|
| ServiceCore: `192.168.1.164 / SG_Portal_DB` | BLOCKED | Certificate root untrusted locally; WDC trust, SQL service key access, network/port, authentication, applied migration baseline, backup/restore, and exact pending SQL not verified. Historical source includes destructive operations. |
| VacanciesPortal: `db85912.public.databaseasp.net / db85912` | BLOCKED | No local migration chain/snapshot; provider TLS/auth, applied schema state, and backup/restore not verified. |

No migrations were deployed. No database schema or records changed. The two databases were not merged or cross-connected.

### Required before a separate read-only connection test

1. For ServiceCore, establish a trusted certificate chain on WDC without weakening `Encrypt=True;TrustServerCertificate=False`; confirm the SQL Server private key remains installed and accessible to its service account.
2. Confirm SQL instance, configured TCP port, TCP/IP, firewall restriction, and approved least-privilege authentication for each target.
3. Verify a recent valid backup and documented restore procedure for each database independently.
4. Resolve VacanciesPortal's schema/migrations strategy; no source migration chain is present.
5. Obtain separate explicit approval for read-only database inspection. Only after reading applied history and actual schema can pending scripts be accurately generated and reviewed.

The databases remain unchanged. No success or migration completion is claimed.
