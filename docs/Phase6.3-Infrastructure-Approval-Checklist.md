# Phase 6.3 – Infrastructure Approval Checklist

All items below are **NOT VERIFIED** and block production until evidenced by the responsible owner.

| Check | Required evidence | Owner | Approval | Blocks? |
|---|---|---|---|---|
| WDC-SERVER-only firewall rule | Exported rule and verified fixed source IP | Network/security | Network change approval | Yes |
| SQL listening port | SQL configuration and scoped firewall rule | DBA/network | Infrastructure approval | Yes |
| Certificate validity/hostname/chain/private key | Certificate inspection and trust-chain evidence | DBA/security | Certificate approval | Yes |
| TLS 1.2 | Schannel/SQL evidence consistent with SQL Server 2019 | DBA/security | Infrastructure approval | Yes |
| Least-privilege identity | Identity and permission review | DBA/security | Access approval | Yes |
| TDE/key recovery decision | Documented decision and recovery procedure | DBA/security | Key-management approval | Yes |
| Data Protection key storage | Protected persistent location and recovery test | Application/ops | Security approval | Yes |
| Backup/restore | Successful restore evidence and retention policy | DBA/ops | DR approval | Yes |
| Disaster recovery/rollback | Tested runbook and rollback artifact | Ops/release | Change approval | Yes |
| Monitoring/alerting | Dashboards, alerts, and on-call ownership | Ops/security | Operations approval | Yes |
| Windows hardening | Baseline/compliance evidence | Infrastructure | Security approval | Yes |
| IIS/app-pool identity | Reviewed IIS/site/app-pool configuration | Web/infrastructure | Deployment approval | Yes |

No item is marked complete based solely on source code or local builds.
