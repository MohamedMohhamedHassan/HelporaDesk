# Phase 6.2.1 – Build and Test Results

## Decision

**PASS for local builds and static checks.** Runtime and integration verification remain out of scope.

| Check | Result |
|---|---|
| ServiceCore Release build | PASS; 0 errors, 11 warnings |
| VacanciesPortal Release build | PASS; 0 errors, 0 warnings |
| Phase3.9Inspector Release build | PASS; 0 errors, 0 warnings |
| Phase 5 static security tests | PASS |
| Vulnerability scans for all three projects | PASS; no vulnerable packages reported |
| Inspector execution | NOT RUN by restriction |
| Database/integration tests | NOT RUN by restriction |

The remaining ServiceCore warnings are NU1510 package-reference warnings. No security advisory was suppressed.
