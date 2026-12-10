# Phase 3.4 — Baseline Preparation

## Preconditions

| Gate | Status |
|---|---|
| Complete target fingerprint | Captured; model equivalence unresolved |
| Pre-company model equivalence | Not proven |
| Recovery lineage approval | Pending |
| Company permission model approval | Pending |
| Baseline history strategy approval | Pending |
| Verified backup | Existing Phase 2.6 backup verified |

## Baseline status

No baseline snapshot or baseline migration was created. No migration-history table was initialized or modified.

Creating a baseline now would risk representing an unverified model as the actual target schema. The current snapshot also includes neither the company entities nor `Projects.CompanyId`, while the current DbContext does.

## Required preparation

After the comparison and design gates pass, prepare a recovery snapshot that exactly matches the verified pre-company schema. The baseline migration must have no operations that recreate existing tables or modify existing records. Historical migrations must remain outside the recovery migration assembly.

## Decision

**NO-GO.** Phase 3.4 cannot begin until the material schema comparison and recovery/company-model approvals are complete.

