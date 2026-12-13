# Phase 7 – Credential Exposure Inventory

Decision: **BLOCKED**

This inventory is intentionally redacted. It records locations and categories only; no secret values are included.

| Location/class | Category | Exposure location | Severity | Apparent state | Action status |
|---|---|---|---|---|---|
| Historical `VacanciesPortal` configuration and generated publish copies | SQL credential/connection string | Current workspace artifacts and Git history | Critical | Unknown; treat as compromised | Rotation required; not performed |
| Historical `VacanciesPortal` configuration and publish copies; ServiceCore SMTP configuration/history | SMTP username/password or app credential | Current workspace artifacts and Git history | Critical | Unknown; treat as compromised | Rotation required; not performed |
| Historical Phase3.9Inspector source and reports | Database credential material | Historical source/report content | Critical | Unknown; Inspector is now offline-only | Rotation/verification required; not performed |
| `publish`, `publish_out`, `publish_output`, `dist*`, nested artifact directories | Connection strings, SMTP/API fields, endpoint and TLS-bypass markers | Generated artifacts | High/Critical | Unknown | Preserve for review; do not deploy |
| `artifacts/Phase3-WDC-SG_Portal` and BuildCheck outputs | Old endpoint/configuration and credential markers | Historical deployment/build artifacts | High | Unknown/stale | Preserve and quarantine pending approval |
| Scripts, logs, test helpers, and documentation | Credential references, endpoint markers, or operational secrets | Current files and historical files | High | Unknown | Review owners and rotate affected services |
| `.vs`, CopilotSnapshots, `bin`, `obj`, and tracked generated content | Possible source/configuration snapshots | Git history and working tree | High | Unknown | Treat as exposed until content review completes |
| Certificate/private-key indicators in historical material | Private key/certificate material | Historical source/docs/artifacts | High | Unknown | Determine whether an actual key was present; revoke/reissue if so |

## Current active configuration observations

The active ServiceCore and VacanciesPortal configuration was inspected without printing values. It targets only `MP-SERVER / SG_Portal_DB`, requires `Encrypt=True`, and explicitly requires `TrustServerCertificate=False`. Active email credential fields are empty rather than embedded credentials. This does not remediate historical exposure or prove that external credentials were rotated.

## Exposure rules applied

- Any credential appearing in a committed file, historical artifact, log, snapshot, or generated package is treated as compromised.
- Deleting a file would not establish safety; no deletion was performed.
- Git history remains retrievable until an approved history-remediation process is completed.
- Secret scanners may produce false positives for key names and validation code; each item still requires owner review without disclosing values.

## Requirement decisions

| Requirement | Decision |
|---|---|
| Current and historical locations inventoried | PARTIAL |
| Secret values excluded from report | PASS |
| Exposed credentials treated as compromised | PASS |
| Credentials rotated or revoked | NOT RUN – separate approval required |
| Historical artifacts deleted | NOT RUN – prohibited in this phase |
| Production unblocked | BLOCKED |
