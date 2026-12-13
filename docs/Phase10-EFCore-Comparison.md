# Phase 10 – EF Core Comparison

Decision: **PARTIAL – STATIC BASELINE ONLY**

The live comparison remains unavailable because no approved port or credential source is available, and the requested TLS bypass conflicts with strict certificate validation.

The local comparison baseline consists of:

- `ServiceCore/Data/ServiceCoreDbContext.cs`.
- ServiceCore and VacanciesPortal EF Core project configuration.
- `ServiceCore/Migrations` and `ServiceCore/Data/Migrations`.
- `ServiceCore/Migrations/ServiceCoreDbContextModelSnapshot.cs`.

The migration files and model snapshot are unchanged relative to the local HEAD baseline. Static review identifies older migrations with column drops/renames, raw SQL, and data-update operations; the newest local migrations are additive but still require live-schema verification.

No live database metadata was available, so missing tables/columns, type mismatches, indexes, constraints, relationships, and applied migration differences cannot be determined.

No automatic migration was generated or executed.
