# Phase 3.2 — Recovery Lineage Implementation Design

## Current architecture

- Active application context: `ServiceCore.Data.ServiceCoreDbContext`.
- Main historical migrations: `ServiceCore/Migrations`.
- Separate data-protection migration: `ServiceCore/Data/Migrations`.
- Current snapshot: `ServiceCore/Migrations/ServiceCoreDbContextModelSnapshot.cs`.
- No design-time recovery context was found.
- Automatic startup migration is hard-disabled; `LegacyStartupDatabaseInitializationEnabled()` returns `false`.

## Proposed recovery lineage

Create a dedicated recovery context and migration assembly for `SG_Portal_DB`, with:

- A verified pre-company model.
- A dedicated migrations directory and namespace.
- A dedicated history table, for example `__ServiceCoreRecoveryMigrationsHistory`.
- A baseline snapshot representing the target schema exactly.
- Historical migrations excluded from the recovery assembly.
- Explicit design-time and runtime guards requiring `SG_Portal_DB`.

The application runtime context must not automatically run recovery migrations. The recovery context should be invoked only by an explicit reviewed migration command or script.

## Discovery safeguards

Before implementation, tooling tests must prove that:

1. The recovery assembly discovers only recovery migrations.
2. Historical migration IDs are absent from the recovery list.
3. The recovery snapshot belongs to the recovery context.
4. The runtime application does not call the recovery migrator.
5. A wrong database name causes an immediate failure.

## Status

This is a proposed design only. No recovery context, assembly, history table, or migration discovery configuration has been implemented.

**Approval required before Phase 3.4.**

