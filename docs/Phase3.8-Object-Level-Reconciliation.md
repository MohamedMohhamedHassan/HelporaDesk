# Phase 3.8 — Object-Level Reconciliation

## Status

**INCOMPLETE.** The target catalog was fingerprinted, but every EF property and relationship has not been proven against the corresponding database facet.

## Reconciliation summary

| Result | Count/status | Evidence |
|---|---:|---|
| Database objects examined | 88 tables, 716 columns, 88 keys, 137 FKs, 227 indexes | Fresh target catalog fingerprint |
| Known EF-only company objects | 12 logical additions | Active DbContext versus target catalog |
| Known database-only objects | Not fully classified | Requires completed one-to-one EF mapping |
| MATCH | Not asserted | Name/count matching is insufficient |
| MISMATCH | Snapshot/company mismatch established | Company model absent from snapshot/target |
| AMBIGUOUS | Unresolved | Existing model/snapshot mappings require facet comparison |
| NOT_VERIFIABLE | Present | Complete EF metadata extraction not completed |

## Known discrepancies

| Object | Database | EF/source | Result | Risk |
|---|---|---|---|---|
| `Companies` | Absent | Active model present | EF_ONLY | Cannot be part of pre-company model |
| Company mapping/history tables | Absent | Active model present | EF_ONLY | Cannot be part of pre-company model |
| `Projects.CompanyId` | Absent | Nullable property/relationship present | EF_ONLY | Must be excluded from pre-company model |
| Snapshot company objects | Absent | Snapshot also absent | Consistent with target for these objects | Does not prove remaining equivalence |
| Existing 716 columns | Present | Requires property/facet mapping | NOT_VERIFIABLE | Baseline could recreate or alter objects |
| Existing 137 foreign keys | Present | Requires ordered relationship comparison | NOT_VERIFIABLE | Delete behavior mismatch risk |
| Existing 227 indexes | Present | Requires full index comparison | NOT_VERIFIABLE | Duplicate/conflicting index risk |

## Company exclusion boundary

The pre-company comparison must exclude all company entities, company history, company mappings, company membership, `CompanyRolePermission`, `CompanyModuleAccess`, and `Projects.CompanyId`. None of those exclusions have been implemented in a recovery context.

## Independent verification

- Target-only catalog queries were read-only.
- No migration or SQL script was generated.
- No snapshot or historical migration file was modified.
- No database write occurred.
- The solution build passed with 0 errors and 2 existing package vulnerability warnings.
- No recovery-model isolation tests exist because no recovery context was created.

## Remaining blockers

1. Complete property-by-property EF metadata extraction for all pre-company entities.
2. Complete key, foreign-key, delete-action, index, default, computed, and facet comparison.
3. Classify database-only objects and EF-only mappings.
4. Create and test an isolated pre-company recovery context only after the comparison is complete.

## Final decision

**INCOMPLETE.** No baseline, migration, SQL, or database modification is authorized by this phase.

