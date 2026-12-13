# Phase 6.3 – Production Approval Checklist

Current status for every item is **NOT VERIFIED**, **BLOCKED**, or **PASS** as shown.

| Group | Approval item | Status | Evidence required | Blocks? |
|---|---|---|---|---|
| A Source/security | Inspector offline-only and excluded from web release | PASS | Phase6.3 Inspector closure | No |
| A Source/security | Runtime auth/authorization/IDOR tests | NOT VERIFIED | Approved non-production test report | Yes |
| B Dependencies/artifacts | Clean dependency scans and fresh artifact scan | PASS | Phase6.3 closure report | No |
| B Dependencies/artifacts | Historical artifacts classified and quarantined | BLOCKED | Artifact owner review | Yes |
| C Credentials | Previously exposed DB/SMTP credentials rotated | BLOCKED | Rotation and revocation evidence | Yes |
| D Database | Least-privilege identity and SQL permissions | NOT VERIFIED | DBA access review | Yes |
| E Network/TLS | WDC-SERVER-only firewall and TLS certificate evidence | NOT VERIFIED | Network/certificate evidence | Yes |
| F Recovery | Backup restore and DR/rollback tests | NOT VERIFIED | Approved DR evidence | Yes |
| G Testing | Runtime/database/deployment smoke testing | NOT VERIFIED | Approved test results | Yes |
| H Deployment | IIS/app-pool/runbook/rollback approval | NOT VERIFIED | Web infrastructure approval | Yes |
| I Operations | Monitoring, alerting, ownership, escalation | NOT VERIFIED | Operations sign-off | Yes |

No production deployment approval is implied by the PASS items.
