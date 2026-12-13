# Phase 7 – Credential Rotation Plan

Decision: **NOT RUN**; rotation is required before production can be considered.

All credentials found in current files, history, logs, snapshots, or generated artifacts must be treated as compromised. No rotation, password change, token revocation, or external-account modification was performed.

| Credential category | Owner | Sequence | Application update | Verification | Recovery |
|---|---|---|---|---|---|
| SQL application identity | DBA/security owner | Create replacement least-privilege identity; validate permissions; rotate; disable old identity after approved validation | Secret store/configuration only; never source or logs | Approved non-production connection and audit review; no production test without approval | Keep old identity disabled but recoverable until change window closes |
| SMTP account/app credential | Messaging owner | Create/rotate credential; update secret store; invalidate old credential | Update secret reference, not committed config | Send controlled test and inspect redacted logs | Restore prior secret only under incident/change approval |
| API keys/tokens | System owner | Identify consumer, issue replacement, update secret store, revoke old token | Update managed secret reference | Provider audit and least-privilege call test | Provider-supported reactivation or new token |
| JWT/signing keys | Application/security owner | Stage new key and overlap window; update validation/signing configuration; retire old key | Secret store/configuration; force key rotation policy | Token issuance/validation and revocation tests | Preserve emergency recovery key under restricted custody |
| Certificates/private keys | PKI owner | Revoke/reissue if private material was exposed; install only in approved change window | Certificate binding/secret store | Chain, hostname, expiry, and private-key validation | Approved prior certificate rollback only if not revoked |
| Default/admin credentials | Application owner/DBA | Identify accounts; set unique managed credentials; disable unused defaults | Secret store and account policy | Login, audit, lockout, and MFA checks | Break-glass account under controlled custody |

## Required evidence before closure

- Owner approval and change records for each credential.
- Provider/DB audit evidence that old credentials are disabled or revoked.
- Redacted application configuration review showing no embedded secrets.
- Secret-store version and recovery evidence.
- Monitoring for failed use of old credentials.

This plan does not authorize any rotation.
