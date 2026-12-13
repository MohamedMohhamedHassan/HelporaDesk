# Phase 9 – EF Core Schema Comparison

Decision: **PARTIAL – STATIC SIDE COMPLETE; LIVE SIDE UNAVAILABLE**

## Static application baseline

The primary context is `ServiceCore/Data/ServiceCoreDbContext.cs`. It exposes the application entities documented in [Phase8-Database-Schema-Assessment.md](Phase8-Database-Schema-Assessment.md), including tickets, projects, users/roles/permissions, companies and mappings, assets, contracts, changes, monitoring, directory objects, audit records, vacancies, and application/supporting tables.

The model snapshot and migration files are present locally and unchanged relative to HEAD. The latest local migrations are additive foundation/history migrations, while older migrations include forward column drops, renames, raw SQL, and data updates that require individual review.

## Live comparison status

| Comparison | Result |
|---|---|
| Missing tables/columns | Not determinable without live metadata. |
| Type/nullability mismatches | Not determinable. |
| Missing indexes/constraints | Not determinable. |
| Foreign-key/relationship mismatches | Not determinable. |
| Existing objects conflicting with proposed changes | Not determinable. |
| Migration history alignment | Not determinable. |

No automatic migration was generated or executed.
