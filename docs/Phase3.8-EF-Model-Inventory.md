# Phase 3.8 — EF Model Inventory

## Source inspected

- `ServiceCore/Data/ServiceCoreDbContext.cs`
- `ServiceCore/Migrations/ServiceCoreDbContextModelSnapshot.cs`
- `ServiceCore/Models/*.cs`
- Fluent model configuration in `ServiceCoreDbContext.OnModelCreating`
- `ServiceCore/Services/HelporaDbContextFactory.cs`
- `ServiceCore/Program.cs`
- Historical migration classes and designer metadata

## Active context inventory

The active `ServiceCoreDbContext` contains 90 `DbSet<>` declarations. Its model-building code includes explicit keys, indexes, relationships, delete behaviors, and company additions.

Company-related active model additions include:

- 11 company/membership/audit/history entities.
- Nullable `Project.CompanyId` and a non-cascading company relationship.
- Unique department/location mapping indexes.
- Unique `(UserId, CompanyId)` membership index.
- Non-cascading company/history foreign keys.

The active model also retains existing cascading relationships in unrelated legacy areas. These were not changed in Phase 3.8.

## Snapshot inventory

The current snapshot contains no occurrences of:

- `Companies`.
- `CompanyAccessControlStates`.
- Company mapping entities.
- Company membership/history entities.
- `Projects.CompanyId`.

The snapshot has 80 `ToTable` entries, 684 property declarations, 80 key declarations, 134 index declarations, and 128 relationship declarations by source-level counting. These counts are not treated as equivalence proof.

## Migration architecture

The active runtime uses `HelporaDbContextFactory` and `ServiceCoreDbContext`. No recovery DbContext or separate recovery migration assembly exists. Automatic startup migration is disabled.

## Known EF-only additions

The company entities and `Project.CompanyId` are represented in EF source but absent from the target database. They must be excluded from a pre-company model.

