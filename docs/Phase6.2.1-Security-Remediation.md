# Phase 6.2.1 – Security Remediation

## Decision

**PASS for the Inspector remediation.**

`tools/Phase3.9Inspector/Program.cs` is now offline-only static analysis. It:

- Reads repository source and migration filenames only.
- Produces a local static report.
- Contains no SQL client usage, SQL commands, database connection creation, endpoint discovery, credentials, or production database target.
- Does not execute migrations or contact any server.

The project reference to ServiceCore was removed from `Phase3.9Inspector.csproj`, so the Inspector no longer inherits ServiceCore's database dependency graph.

VacanciesPortal was also remediated after the boundary scan found an unauthorized endpoint:

- `VacanciesPortal/appsettings.json` now contains only MP-SERVER / SG_Portal_DB with `Encrypt=True` and `TrustServerCertificate=False`.
- Email username/password values are empty configuration placeholders rather than committed credentials.
- `VacanciesPortal/Program.cs` validates the approved server, database, encryption, and certificate-validation settings and fails closed otherwise.

No credential rotation was performed. Previously exposed values must be treated as compromised.
