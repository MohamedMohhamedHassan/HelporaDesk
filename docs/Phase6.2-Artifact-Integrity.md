# Phase 6.2 – Artifact Integrity

## Status

**PARTIAL.** The latest isolated artifacts pass static checks; the repository contains many historical artifacts that are not approved for release.

Latest isolated artifact root:

`D:\ASU_IT_End\Projects\ServiceCore\phase6.1-output-20261211`

The root contains 815 files. Its dependency manifests were generated on 2026-12-11 and include:

- ServiceCore: Microsoft.Bcl.Cryptography/10.0.16.
- Phase3.9Inspector: Microsoft.Bcl.Cryptography/10.0.16.
- VacanciesPortal: no Microsoft.Bcl.Cryptography entry.
- No old endpoint or `TrustServerCertificate=True` marker found in the new output.

The newest manifest hashes were captured during assessment. The artifacts were not transferred or deployed.

Classification:

- Latest isolated Phase 6.1 output: **SAFE for further review**, not deployment-approved.
- Existing `dist*`, `publish*`, `TempPublish*`, `Pub_*`, `ForcedPublish`, `PatchPublish`, and `artifacts` directories: **UNSAFE or NEEDS REVIEW** because they are historical, mixed-version, or contain legacy endpoint/configuration evidence.
- `ServiceCore/Program.cs.orig`: **UNSAFE** as source evidence because it contains an old SQLExpress/trust-bypass fallback.
- `tools/Phase3.9Inspector` output/source: **UNSAFE pending remediation** because its source contains the trust-bypass SQL inspection path.

No artifact was deleted or overwritten.
