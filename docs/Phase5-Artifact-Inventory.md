# Phase 5 – Publish and Deployment Artifact Inventory

**Status: BLOCKED**

Artifacts were inventoried and preserved. None were deleted, overwritten, transferred, or deployed.

## Top-level artifact families

| Family | Instances reviewed | Classification | Reason |
|---|---:|---|---|
| `publish`, `publish_out`, `publish_output`, `publish_vacancies` | 4 | UNSAFE / NEEDS REVIEW | Generated configurations include old targets, credentials, or non-compliant certificate flags. |
| `dist`, `dist_*` | 10 | UNSAFE / NEEDS REVIEW | Historical deployment packages and configuration variants; not rebuilt from Phase 5 source. |
| `TempPublish_v3` through `TempPublish_v8` | 6 | NEEDS REVIEW | Generated/partial packages; provenance and configuration scan required. |
| `Pub_152337`, `Pub_161120`, `Pub_161650`, `Pub_194349` | 4 | NEEDS REVIEW | Historical publish outputs; do not deploy. |
| `ForcedPublish`, `PatchPublish` | 2 | NEEDS REVIEW | Partial/hotfix outputs; provenance and scan required. |
| `artifacts` | 1 family | UNSAFE / NEEDS REVIEW | Contains prior Phase 3 outputs and configuration variants; not a Phase 5 build. |
| `ServiceCore/phase5-build/bin` | 1 failed local build output | UNSAFE / NEEDS REVIEW | First isolated build copied pre-existing historical content before project exclusions were tightened; not deployable. |
| `ServiceCore/phase5-build2/bin` | 1 new build output | SAFE for scan result / NOT APPROVED FOR DEPLOYMENT | Built from remediated source; scan found 0 prohibited-marker files and 0 copied historical-artifact directories. It has not been transferred or deployed. |

## Release rule

All existing packages are non-deployable until a new build is produced from the remediated source, its configuration is scanned for old endpoints/credentials/`TrustServerCertificate=True`, and a separate deployment approval is granted.
