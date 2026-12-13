# Phase 6.2 – Remaining Risks

## Decision

**BLOCKED.**

Remaining risks:

- Active Phase3.9Inspector code contains a trust-bypass SQL connection and a database username.
- Historical and untracked artifacts contain legacy endpoints, old configurations, or potentially exposed credentials; they remain preserved and unapproved.
- No live database, SQL certificate, firewall, SQL permission, backup, restore, DR, or server-hardening verification exists.
- No automated test project was discovered; runtime security behavior is unverified.
- The unreachable legacy startup block contains raw SQL/schema/seed logic and should be removed or isolated after separate review.
- The app uses a database-persisted Data Protection key strategy in production code, but host permissions, recovery, and operational key protection are unverified.
- `TrustServerCertificate=True` remains in the Inspector source and therefore fails the strict configuration requirement for the reviewed active project set.

Recommended next phase: **Phase 6.3 – Approved remediation of the Inspector/tooling and artifact release boundary**, followed by a separately approved infrastructure verification phase. Do not deploy until both are complete.

No database, server, migration, credential, firewall, IIS, certificate, file-transfer, backup, restore, or deployment operation was performed.
