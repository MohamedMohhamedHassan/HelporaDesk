# Phase 6.2.1 – Inspector Root Cause

## Decision

**PASS.** The original finding was confirmed in `tools/Phase3.9Inspector/Program.cs`.

The tool previously created a SQL connection using a fixed database username, an environment password, the approved production server/database, and `TrustServerCertificate=True`. It opened the connection and executed catalog SQL. The project also referenced ServiceCore, inheriting database-related dependencies.

The Inspector was not executed during this phase.

## Secondary boundary finding

The repository scan also found an exposed legacy VacanciesPortal connection string and SMTP credential values in `VacanciesPortal/appsettings.json`. Those values were removed from the active configuration, and VacanciesPortal was changed to the approved MP-SERVER / SG_Portal_DB target with strict TLS. The exposed credentials remain subject to separate rotation; no rotation was performed.
