# Phase 3.9 — Automated EF Core and SQL Server Metadata Reconciliation

## Final status

**INCOMPLETE.** The target metadata and EF model/snapshot exports were generated successfully, but complete facet-by-facet equivalence is not proven. No baseline, migration, SQL deployment script, or database write was performed.

## Target verification

- Server: `MP-SERVER`
- Database: `SG_Portal_DB`
- Target identity was checked by `DB_NAME()` and `@@SERVERNAME` inside the inspector.
- Old database: not accessed.

## Generated artifacts

Database exports:

- [tables.json](phase3.9/database/tables.json)
- [columns.json](phase3.9/database/columns.json)
- [keys.json](phase3.9/database/keys.json)
- [foreign-keys.json](phase3.9/database/foreign-keys.json)
- [indexes.json](phase3.9/database/indexes.json)
- [other-objects.json](phase3.9/database/other-objects.json)
- [target.json](phase3.9/database/target.json)

EF exports:

- [active-model.json](phase3.9/ef/active-model.json)
- [snapshot-model.json](phase3.9/ef/snapshot-model.json)

Reconciliation exports:

- [database-vs-active-ef.json](phase3.9/reconciliation/database-vs-active-ef.json)
- [database-vs-snapshot.json](phase3.9/reconciliation/database-vs-snapshot.json)
- [reconciliation-summary.md](phase3.9/reconciliation/reconciliation-summary.md)

The standalone exporter is [Program.cs](../tools/Phase3.9Inspector/Program.cs), with project file [Phase3.9Inspector.csproj](../tools/Phase3.9Inspector/Phase3.9Inspector.csproj).

## Coverage

| Category | Exported count |
|---|---:|
| Target tables | 88 |
| Target columns | 716 |
| Target key rows | 94 ordered key-column rows; 88 key constraints in the fingerprint |
| Target foreign-key rows | 137 ordered foreign-key column rows |
| Target index rows | 251 ordered index-column rows; 227 indexes in the fingerprint |
| Active EF entities | 96 |
| Active EF properties | 803 |
| Snapshot entities | 80 |
| Snapshot properties | 615 |

Composite keys and indexes expand into multiple ordered JSON rows; this explains the difference between constraint/index counts and export row counts.

## Table-set reconciliation

### Database versus active EF

- Table-set MATCH: 85
- DATABASE_ONLY: 3
- EF_ONLY: 11

### Database versus snapshot

- Table-set MATCH: 80
- DATABASE_ONLY: 8
- EF_ONLY: 0

These are table-set results only, not equivalence results. Property facets, conversions, ordered relationships, and every index facet must still be reviewed before recovery.

## Company exclusion analysis

The active EF model contains company-related entities absent from the target, including `Companies`, `CompanyAccessControlStates`, mapping tables, membership tables/events, mapping history, audit history, and `RolePermissionHistory`. `Projects.CompanyId` is also active-model-only because the target column is absent.

The snapshot contains no company additions, but that does not prove the remaining snapshot model matches the target.

## Metadata and reproducibility

- Hash algorithm: SHA-256 for generated artifact hashes.
- Database catalog projections are sorted by schema/object/ordinal/order fields where applicable.
- SQL catalog query source: `tools/Phase3.9Inspector/Program.cs`.
- EF API source: `IModel.GetEntityTypes()`, relational table/property metadata, keys, foreign keys, and indexes.
- Snapshot source: instantiated current `ServiceCoreDbContextModelSnapshot` in memory; it was not edited.
- Inspector run: `dotnet run --project tools/Phase3.9Inspector/Phase3.9Inspector.csproj --no-restore -- D:\ASU_IT_End\Projects\ServiceCore`.
- Database password was supplied through `PHASE39_DB_PASSWORD` and was not written to exports or reports.

## Artifact hashes

| Artifact | SHA-256 |
|---|---|
| `database/tables.json` | `BACD848C5D79EA21E7CB8588BB41E64607CE783EAEC0B39DC5A9596D62B4DE75` |
| `database/columns.json` | `03AB0C184580A1E88956E5D18F80E8EBA09E072393A10E62DAE9F947AD841CA5` |
| `database/keys.json` | `AE7E39BAFF7BD8790EF5B34C8DB9D4691AE7CBDC4C951B5BB021FB7813FD3C78` |
| `database/foreign-keys.json` | `03A24DC11991A12D46B2B694F150D420E475CAE6881CDFED6D45A79E4CD831D1` |
| `database/indexes.json` | `CAC5706DC40974B5162374CEDB3C7C32FE376385806E51F07E054E9C6B214937` |
| `database/other-objects.json` | `AB86214E87C1DF4491B62398F6009F2C39D4EC88B366AE060D3B4D5A7C167394` |
| `ef/active-model.json` | `19372043DEE283B29FE3BA8DB5D0B6BC6D3E02154C0336C219939BD40FA20EA6` |
| `ef/snapshot-model.json` | `E486E59BD51B96A914A63A3F7BA3E8387692B141387B6428274F4192260FAA0C` |
| `reconciliation/database-vs-active-ef.json` | `75BBE4E332F01D38087B62D96406D1E43FA4275AD9E408D2DE4E6C4BDC196A0D` |
| `reconciliation/database-vs-snapshot.json` | `62EBE4DE84A5793B35A29D611644EC55C507D20DB3F8BF7D69A89AE5FBBE31F1` |

## Verification

- Catalog queries were `SELECT`/metadata queries only.
- No migration or baseline was generated.
- No snapshot or historical migration was modified.
- No database write occurred.
- No deployment occurred.
- Solution build passed: 0 errors, 2 existing package vulnerability warnings.

## Blockers

1. The automated export does not yet produce a complete normalized one-to-one facet comparison for every EF property, conversion, relationship, and index.
2. The active model includes company additions that must be excluded from a pre-company model.
3. The current snapshot is not a proven representation of the target schema.

## Decision

**INCOMPLETE.** Do not create a recovery baseline, migration, or SQL script until the unresolved object-level comparison is completed and reviewed.

