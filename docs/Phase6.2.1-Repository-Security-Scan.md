# Phase 6.2.1 – Repository Security Scan

## Decision

**PASS for approved active source and new artifacts; PARTIAL for the repository as a whole.**

Active Inspector source scan: clean for SQL client APIs, database connection creation, fixed usernames, password variables, production endpoints, and `TrustServerCertificate=True`.

Approved active configuration scan: clean for old endpoints, fallback names, SQLExpress, and permissive certificate validation. ServiceCore and VacanciesPortal both target MP-SERVER / SG_Portal_DB with strict TLS.

Fresh final artifact scan: clean for old endpoints, old database names, fixed usernames, password assignments, and TLS bypass markers.

The complete repository still contains preserved historical artifacts, scripts, reports, and evidence files with legacy patterns. They were not deleted or overwritten. Examples include historical publish directories, `ServiceCore/Program.cs.orig`, `test_conn.cs`, and old deployment/synchronization scripts. These remain unsafe or require review and are not approved release inputs.

No secret value is reproduced in this report.
