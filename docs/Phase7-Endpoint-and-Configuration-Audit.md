# Phase 7 – Endpoint and Configuration Audit

Decision: **PARTIAL**, with production release **BLOCKED**.

## Active source/configuration review

| Area | Result | Evidence |
|---|---|---|
| ServiceCore production target | PASS | `ServiceCore/Program.cs:864-867` rejects targets other than MP-SERVER / SG_Portal_DB. |
| ServiceCore TLS settings | PASS | `ServiceCore/Program.cs:872-873` requires explicit `TrustServerCertificate=False`; active config requires encryption. |
| VacanciesPortal target | PASS | `VacanciesPortal/Program.cs:35-39` rejects other server/database/TLS settings. |
| Fail-closed startup | PASS | Required secure configuration is validated and invalid values throw. |
| Alternate endpoint probing/fallback | PASS in inspected active paths | Removed router/worker paths and no approved fallback was found in active configuration. Runtime proof was not performed. |
| Phase3.9Inspector database dependency | PASS | Inspector is offline-only and has no active database project dependency. |
| Historical artifacts and scripts | BLOCKED | Old endpoints, credential markers, and TLS-bypass markers remain in preserved artifacts/history. |
| Credential safety | BLOCKED | Historical exposure remains unrotated/unverified. |

## Scope limitation

This is a static audit. It does not verify network isolation, SQL Server certificate state, DNS, firewall rules, runtime connection behavior, or server configuration. No database, SQL endpoint, old server, or approved server was contacted.

## Required closure

Reconcile the release source, quarantine/classify artifacts, rotate exposed credentials under separate approval, and perform an independently approved runtime/infrastructure verification. Do not deploy any existing artifact.
