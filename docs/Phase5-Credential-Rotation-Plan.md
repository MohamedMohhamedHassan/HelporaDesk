# Phase 5 – Credential Rotation Plan

**Status: NOT RUN**

Rotation requires separate explicit approval and administrator coordination. No credential was changed.

1. Identify every database, SMTP, API, directory, certificate/private-key, deployment-share, and signing credential in the redacted inventory.
2. Treat all values found in source, artifacts, logs, scripts, test files, or Git history as compromised.
3. Create replacement credentials in the approved secret store; do not place them in source, appsettings committed to Git, artifacts, logs, or command-line history.
4. Provision the database identity only for `SG_Portal_DB` with least privilege; separately verify no `sysadmin` or broad server rights.
5. Rotate SMTP/API/directory credentials and revoke old tokens/keys according to each provider’s procedure.
6. Review certificate/private-key exposure and issue/revoke certificates through the approved PKI process.
7. Update only protected deployment configuration after source and artifact scans pass.
8. Verify application startup and authentication without logging secret material.
9. Revoke old credentials and record owner, timestamp, scope, evidence, and rollback contact.
10. Preserve artifacts/history for forensic and collaboration review; do not rewrite Git history without a separate recovery plan.

**Stop condition:** Do not perform rotation until separately approved.
