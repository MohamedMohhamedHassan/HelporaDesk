# Phase 6.3 – Credential Rotation Readiness

## Status

**BLOCKED / NOT VERIFIED.** No credential rotation was performed.

| Secret type | Previous exposure location | Active source now | Required action | Owner / approval |
|---|---|---|---|---|
| Legacy database credential | `VacanciesPortal/appsettings.json` and historical publish artifacts | Removed from active configuration; historical copies may remain | Rotate/revoke the database identity, review permissions, and verify no old credential works | DBA + security owner; explicit change approval |
| SMTP credential | `VacanciesPortal/appsettings.json` and historical artifacts | Removed from active configuration; historical copies may remain | Revoke/rotate SMTP credential and verify mail configuration through a secret provider | Messaging owner + security owner; explicit approval |
| Inspector database password mechanism | Former `tools/Phase3.9Inspector/Program.cs` | Removed from active source | Confirm any previously issued credential is rotated if it was ever provisioned | DBA/security owner; explicit approval |
| JWT/Data Protection/AD secrets | Configuration key names in active source/config | Values are not reported; operational storage is not verified | Verify secret-provider injection, access control, recovery, and rotation schedule | Application owner + security owner |

Treat all previously exposed credentials as compromised until rotation and post-rotation verification are complete. Do not delete files as a substitute for rotation or history review.
