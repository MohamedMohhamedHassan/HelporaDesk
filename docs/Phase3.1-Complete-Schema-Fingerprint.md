# Phase 3.1 — Complete Target Schema Fingerprint

## Target identity

Fresh read-only catalog capture verified:

- Database: `SG_Portal_DB`
- Server: `MP-SERVER`
- Capture timestamp: `2026-12-09 17:23:55.5648240` (SQL Server time)

No old database was accessed. No database write occurred.

## Deterministic catalog fingerprint

The fingerprint was generated from sorted SQL Server catalog projections. It includes object names, schemas, types, column metadata, nullability, identity flags, defaults, computed definitions, keys, foreign keys, delete/update actions, indexes, checks, views, sequences, and triggers.

| Catalog part | Count | SHA-256 fingerprint |
|---|---:|---|
| User tables | 88 | `29055478A49C8D15A7701080FD0E942C043EC468F6AAACC0231258529C13C8E0` |
| Columns | 716 | `08F18A4CC951C8D871737808BEA8542E4A4FE40C173101AABF517444BED28BE6` |
| Primary/unique keys | 88 | `F168603155583DE5281918EC427F892E2F92BC0234A70A4B9ACCCBCE7D6B7697` |
| Foreign keys | 137 | `8A42EE58D9B5FF9E159E40A21938F65E0110B5B5D88C6D23CD0570004AC27B37` |
| Indexes | 227 | `A36EBB1117CD3DA625E04C019738DBB4266F3E0229957919AC809545EADF6FA8` |
| Check constraints | 0 | Empty |
| User views | 0 | Empty |
| Sequences | 0 | Empty |
| User triggers | 0 | Empty |

The column fingerprint includes SQL type, length, precision, scale, nullability, identity flag, default definition, and computed definition. No business values were included.

## Company-object comparison

All requested company objects were absent from the target, and `Projects.CompanyId` was absent:

`Companies`, `CompanyAccessControlStates`, `CompanyDepartmentMappings`, `CompanyLocationMappings`, `UserCompanyMemberships`, `UserCompanyMembershipEvents`, `CompanyMappingAudits`, `CompanyDepartmentMappingHistory`, `CompanyLocationMappingHistory`, `ProjectCompanyMappingHistory`, `RolePermissionHistory`, and `Projects.CompanyId`.

## EF comparison status

The current DbContext defines the company/history entities and `Project.CompanyId`, but the current snapshot does not. The target fingerprint therefore cannot be equivalent to the current company-extended model.

The pre-company model has not yet been proven equivalent to all 716 target columns and all keys/indexes/relationships. Aggregate table counts are not sufficient for that proof.

## Baseline decision

**NO-GO.** Material model/snapshot differences remain unresolved. Baseline preparation must not begin.

