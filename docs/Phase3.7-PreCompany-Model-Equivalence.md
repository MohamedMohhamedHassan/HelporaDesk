# Phase 3.7 — Pre-Company EF Core Model Equivalence

## Final decision

**INCOMPLETE — equivalence is not proven.**

This phase performed source inspection and used the target-only schema fingerprint. No old database was accessed, no database write occurred, no migration was executed, and no baseline was created.

## Target identity and fingerprint

The target was verified as `SG_Portal_DB` on `MP-SERVER`.

Fingerprint reference:

[Phase3.1-Complete-Schema-Fingerprint.md](Phase3.1-Complete-Schema-Fingerprint.md)

Fresh catalog counts:

- 88 user tables.
- 716 columns.
- 88 primary/unique keys.
- 137 foreign keys.
- 227 indexes.
- No user checks, views, sequences, or triggers were reported.

All requested company objects and `Projects.CompanyId` are absent from the target.

## Active model findings

`ServiceCoreDbContext` currently includes:

- `Companies`.
- `CompanyAccessControlStates`.
- Department/location mapping entities.
- User company membership and membership events.
- Company mapping audit/history entities.
- `RolePermissionHistory`.
- `Project.CompanyId` and its company relationship.

The active model therefore cannot be used directly as the expected pre-company model.

The current snapshot does not contain those company entities or `Projects.CompanyId`. It is not sufficient evidence that the remaining 716 target columns, keys, indexes, defaults, and relationships match the target.

## Reconstruction result

An independent pre-company DbContext was not created. Creating one by copying or selectively ignoring entities without a complete object-by-object comparison would create an unverified model and could produce unsafe baseline SQL.

The active application DbContext was not changed to force a pre-company shape.

## Required comparison

The following comparisons remain unresolved:

- Every target column against its EF property, type, length, precision, scale, and nullability.
- Identity seeds and increments.
- Default and computed definitions.
- All primary and unique keys.
- All foreign-key column order and delete/update behaviors.
- All 227 indexes and included/filter columns.
- Any target-specific SQL objects outside the current model.

Aggregate table counts and deterministic catalog hashes do not prove equivalence.

## Isolation verification

Not applicable: no recovery DbContext was implemented. Consequently, the following were not claimed:

- Recovery migration discovery.
- Historical migration exclusion through tooling.
- Recovery snapshot consistency.
- Baseline generation.

## Build and tests

The existing solution build passed with 0 errors and 2 existing package vulnerability warnings. No recovery-model tests or migration discovery tests were added because the recovery model was not safely established.

## Next safe action

Create an independent pre-company model only after a complete metadata comparison has been produced and reviewed. That model must be validated against the target fingerprint before any baseline or migration work begins.

## Status

**Equivalence: INCOMPLETE**  
**Baseline eligibility: NO-GO**  
**Migration generation: NOT PERFORMED**  
**Database changes: NONE**

