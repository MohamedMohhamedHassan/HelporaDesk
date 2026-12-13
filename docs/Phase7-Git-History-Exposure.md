# Phase 7 – Git History Exposure

Decision: **BLOCKED**

## Findings

- The GitHub repository is public and its default branch is `main` at `225c4f5c0af38774b8bb75a26b1d95aae75f89df` ([repository](https://github.com/MohamedMohhamedHassan/HelporaDesk)).
- The local feature HEAD is not the GitHub default-branch baseline; it is 16 commits ahead.
- Read-only history searches identified historical occurrences of SQL authentication material, old endpoints, `TrustServerCertificate=True`, SQL Express markers, and database credential names in source, documentation, and Inspector history. Values are intentionally omitted.
- Tracked `.vs`/CopilotSnapshots and other generated content are present in the repository comparison/history.
- No Phase 6, 6.1, 6.2, 6.2.1, or 6.3 commit was identified by the read-only GitHub commit searches.

## Consequence

Historical values and old configuration remain potentially retrievable. A clean current working file does not remove the exposure. No claim is made that any credential is inactive, rotated, revoked, or unrecoverable.

## Separate remediation proposal (not executed)

1. Identify and notify owners of every credential category.
2. Rotate/revoke affected credentials first, with service-specific rollback plans.
3. Preserve an evidence copy under approved access controls.
4. Prepare a reviewed history-cleaning plan with repository-owner and collaborator approval.
5. Execute history remediation only under that separate approval, then verify all refs, forks, caches, packages, and release artifacts.
6. Add secret scanning and generated-file exclusions before the next approved release.

No history rewrite, force-push, branch deletion, or remote modification was performed.
