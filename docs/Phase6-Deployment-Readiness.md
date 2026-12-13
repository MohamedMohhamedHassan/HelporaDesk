# Phase 6 – Deployment Readiness

**Status: BLOCKED – documentation only**

## WDC-SERVER requirements

- Windows Server 2022 with the approved .NET 10 ASP.NET Core Hosting Bundle/runtime installed by the server administrator.
- IIS configuration reviewed separately; no IIS changes were made.
- Application pool identity and least-privilege access to the deployment directory and Data Protection key store.
- Protected production configuration/secret provider; no credentials in source or generated artifacts.
- Data Protection keys persisted to the approved protected store with ACL, backup, and recovery evidence.
- SQL connection configured only for MP-SERVER / SG_Portal_DB with `Encrypt=True` and `TrustServerCertificate=False`.
- TLS 1.2/certificate validation confirmed by infrastructure administrators; no live test was performed here.
- WDC-SERVER remains the only authorized application server; firewall/SQL access controls remain unverified.

## Rollback plan

1. Preserve the current approved net8 deployment package and configuration under change control.
2. Stop the application through an approved IIS change window.
3. Restore the prior package/configuration without changing database schema or data.
4. Verify application health and record evidence.
5. Do not run migrations as part of rollback.

No file was copied to `\\WDC-SERVER\SG_Portal`, and no deployment was performed.
