# Phase 6.3 – Test Coverage and Operational Plan

## Current evidence

- Release builds: PASS for all three active projects.
- Phase 5 static security tests: PASS.
- Vulnerability scans: PASS.
- `dotnet test ServiceCore.slnx -c Release --no-restore --no-build -v:minimal`: exit 0, but no test projects/tests were discovered.
- Runtime, integration, database, deployment smoke, and rollback tests: NOT RUN.

## Proposed approved non-production test phase

1. Add/identify a disposable non-production environment with approved test data.
2. Test login, password hashing/rehash, AD/Negotiate behavior, deactivation, logout, and session invalidation.
3. Test permission mappings, unknown-action fail-closed behavior, Admin bypass, and IDOR ownership boundaries.
4. Test antiforgery on every state-changing MVC action.
5. Test upload validation, authorized download, preview, deletion, and path traversal defenses.
6. Test monitoring and enrollment authorization, rate limits, and error responses.
7. Test strict SQL certificate validation and connection failure behavior without fallback.
8. Test startup with missing/invalid production configuration and verify fail-closed behavior.
9. Run deployment smoke, backup/restore, rollback, and monitoring checks only after separate infrastructure approval.

No test result is fabricated for these proposed checks.
