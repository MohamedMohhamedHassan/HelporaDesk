# Phase 5 – Test Results

**Status: PASS for static/build checks; infrastructure checks remain NOT RUN**

## Static security tests

Added `tests/Phase5SecurityTests.ps1`. It checks, without opening a connection:

- exact MP-SERVER / SG_Portal_DB target;
- explicit `Encrypt=True` and `TrustServerCertificate=False`;
- absence of endpoint-router/fallback markers in active source;
- removal of the multi-endpoint sync worker;
- fail-closed validation hooks;
- no embedded SQL credentials in active production configuration;
- no company-isolation enablement in active startup code.

The script does not connect to SQL, execute SQL, run migrations, or verify network isolation.

## Required commands and status

| Check | Status |
|---|---|
| `pwsh -File tests/Phase5SecurityTests.ps1` | PASS |
| `dotnet build ServiceCore/ServiceCore.csproj --no-restore` | PASS using isolated `phase5-build2/bin` output; 0 errors, 212 warnings |
| New-build configuration/artifact scan | PASS; 0 prohibited-marker files and 0 unwanted historical-artifact directories |
| Available automated test projects | NOT FOUND in repository scan |
| Database/network/firewall/certificate tests | NOT RUN by restriction |

The build emitted existing warnings, including package vulnerability warnings for `Microsoft.AspNetCore.Authentication.Negotiate` 8.0.17 and compiler/nullability/platform warnings. These require separate dependency and code-quality review. The final result remains BLOCKED for deployment because credential rotation, artifact approval, and infrastructure verification are outstanding.
