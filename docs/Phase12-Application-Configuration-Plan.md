# Phase 12 – Application Configuration Plan

Decision: **PARTIAL – PLAN ONLY; NO CHANGES APPLIED**

## Current state

| Project | Current server setting | Database | TLS settings | Assessment |
|---|---|---|---|---|
| ServiceCore | `192.168.1.164` | `SG_Portal_DB` | `Encrypt=True`, `TrustServerCertificate=False` | Aligned with the confirmed IP statically. |
| VacanciesPortal | `MP-SERVER` | `SG_Portal_DB` | `Encrypt=True`, `TrustServerCertificate=False` | Not aligned to one shared IP-based environment configuration. |

ServiceCore fail-closed validation accepts only `192.168.1.164` and `SG_Portal_DB`. VacanciesPortal validation still requires `MP-SERVER` and `SG_Portal_DB`. No alternative fallback should be retained in an approved release configuration.

## Proposed future alignment

After certificate identity, client hostname, port, and authentication requirements are confirmed, both projects should consume one environment-specific protected configuration source containing only the approved database and strict TLS settings. The source must not contain credentials, fallback aliases, or alternate databases.

No configuration change was made because the phase explicitly requires certificate and connection requirements to be confirmed first.
