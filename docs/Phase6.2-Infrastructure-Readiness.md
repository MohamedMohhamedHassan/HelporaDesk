# Phase 6.2 – Infrastructure Readiness

## Status

**BLOCKED / NOT VERIFIED.** No infrastructure operation or connectivity test was performed.

Static application configuration contains the approved target and strict settings:

`MP-SERVER / SG_Portal_DB / Encrypt=True / TrustServerCertificate=False`

The following remain **NOT VERIFIED** and are release gates:

- Only WDC-SERVER can reach MP-SERVER on the verified SQL listening port.
- WDC-SERVER fixed IP and firewall scope.
- SQL Server fixed port and inbound rule scope.
- SQL certificate hostname, trust chain, expiry, and private key.
- Least-privilege application identity and SQL permissions.
- SQL Server 2019 servicing/security patch level beyond the reported RTM baseline.
- TDE decision and key recovery.
- Always Encrypted assessment, if required.
- Data Protection key persistence and recovery on the production host.
- Backup integrity, restore test, disaster recovery, rollback, monitoring, alerting, and server hardening.

These checks require separately approved infrastructure work and must not be inferred from source tests.
