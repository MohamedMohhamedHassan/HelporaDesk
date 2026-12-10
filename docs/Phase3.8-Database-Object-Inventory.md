# Phase 3.8 — Database Object Inventory

## Target

- Server: `MP-SERVER`
- Database: `SG_Portal_DB`
- Capture: `2026-12-09 17:23:55.5648240` SQL Server time
- Access: target-only catalog queries
- Writes: none

## Coverage

| Category | Count | Fingerprint/reference |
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

The column projection included ordinal, name, SQL type, length, precision, scale, nullability, identity flag, default definition, and computed definition. Foreign-key projections included ordered columns, referenced columns, and delete/update actions. Index projections included order, included columns, filters, uniqueness, and disabled state.

## Company-object result

The following target objects returned absent:

`Companies`, `CompanyAccessControlStates`, `CompanyDepartmentMappings`, `CompanyLocationMappings`, `UserCompanyMemberships`, `UserCompanyMembershipEvents`, `CompanyMappingAudits`, `CompanyDepartmentMappingHistory`, `CompanyLocationMappingHistory`, `ProjectCompanyMappingHistory`, `RolePermissionHistory`, and `Projects.CompanyId`.

## Completeness limitation

The catalog counts and deterministic hashes reconcile with the Phase 3.1 fingerprint. A full human-readable 716-row export was not embedded in this report; the deterministic catalog query and hashes are the review artifact. The one-to-one EF comparison remains incomplete.

