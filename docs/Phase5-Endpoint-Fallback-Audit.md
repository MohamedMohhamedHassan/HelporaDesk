# Phase 5 – Endpoint and Fallback Audit

**Status: PARTIAL**

## Remediation completed

- Removed the runtime `DatabaseConnectionRouter` and its Local/Peer/Cloud probing.
- Removed the multi-database `DatabaseSyncWorker`, which opened all configured endpoints and synchronized data.
- Changed `HelporaDbContextFactory` to receive one immutable connection string at startup.
- Removed `VacanciesConnection` fallback behavior.
- Added fail-closed validation requiring exactly `MP-SERVER` / `SG_Portal_DB`, `Encrypt=True`, and `TrustServerCertificate=False`.
- Removed endpoint failover configuration from active `ServiceCore/appsettings.json`.
- Added `tests/Phase5SecurityTests.ps1` for static source/configuration checks.

## Static audit result

| Requirement | Result | Notes |
|---|---|---|
| One explicit production target | PASS | Active configuration contains one `DefaultConnection`; startup validates server and database. |
| Failed connection fails closed | PASS (static) | Missing/incorrect target or TLS flags throw during startup; no alternate target is selected. |
| No alternate endpoint probing | PASS (active source) | Router and sync worker removed. Existing old artifacts remain inventoried and are not approved for deployment. |
| No silent database switching | PASS (active source) | Factory uses an immutable connection string. Same-target transient retry remains possible and is not alternate endpoint selection. |
| Development isolated | PARTIAL | `LocalPreview` remains database-free; a separate development database configuration must not be supplied through production deployment inputs. |
| Network isolation | NOT RUN | Source tests cannot verify WDC-SERVER IP, firewall rules, SQL listener, or server access controls. |

## Remaining review

Do not deploy an existing artifact. Build a new artifact from reviewed source, scan it, and obtain separate approval before any transfer or deployment.
