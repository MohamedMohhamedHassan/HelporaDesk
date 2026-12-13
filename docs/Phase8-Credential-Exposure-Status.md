# Phase 8 – Credential Exposure Status

Decision: **BLOCKED**

This report is redacted. It contains no secret values.

| Location class | Exposure category | Status | Required action |
|---|---|---|---|
| Historical publish/appsettings artifacts | SQL credentials and connection strings | Exposed/unknown | Treat as compromised; rotate with owner approval. |
| Historical publish/appsettings artifacts and SMTP service code/history | SMTP credentials/app credentials | Exposed/unknown | Rotate/revoke with messaging owner approval. |
| Scripts, logs, deployment packages, and snapshots | API tokens, endpoint material, or operational secrets | Exposed/unknown | Owner review and provider rotation where applicable. |
| Historical configuration and backup source | TLS bypass and old endpoint settings | Present in preserved evidence | Quarantine; never deploy. |
| IDE snapshots and generated output | Possible copied configuration/source | Unknown | Preserve for evidence review; exclude from release source. |

The active checked-in application configuration contains the approved target and strict TLS flags, without embedded SQL credentials. That does not prove historical values are inactive, rotated, or unrecoverable.

No credential was rotated, revoked, replaced, or printed in this report. Git history was not rewritten.
