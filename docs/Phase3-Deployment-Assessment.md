# Phase 3 – WDC-SERVER Deployment Assessment

Status: **PARTIAL / PACKAGE DEPLOYED; RUNTIME CONFIGURATION PENDING**

## Approved deployment target

- Server: `WDC-SERVER`
- Directory: `\\WDC-SERVER\\SG_Portal`
- Database: `MP-SERVER / SG_Portal_DB`

The reviewed dashboard/runtime package was copied to `WDC-SERVER`. No IIS configuration was changed and no database operation was performed.

## Local source readiness

- Project: `ServiceCore/ServiceCore.csproj`
- Target framework: `.NET 8`
- ASP.NET Core hosting model: out-of-process
- Runtime dependencies include SQL Server, cookie/JWT/Negotiate authentication, SignalR, data protection, AD integration, and background workers.
- Company isolation remains disabled; no activation was performed.
- Automatic startup schema initialization is hard-disabled in the current source.

## Source risks before release

- The working tree is dirty and includes untracked publish/SQL artifacts. Release packaging must use only the intended source project and must exclude those artifacts.
- The active model snapshot does not include the company model and the two latest company migrations lack designer files.
- Existing historical migrations are not safe to replay without a proven baseline.
- Production secrets and the target connection must be supplied through secure server configuration, never committed to the package.
- Storage paths require explicit WDC configuration; no legacy file-server fallback is retained in the hardened source.

## Package policy

The package must contain the output of a clean, reviewed `dotnet publish` from the intended commit only. Do not copy `ServiceCore/publish`, `publish_output`, `dist_*`, `TempPublish_*`, or other existing artifacts.

## Local package prepared

A local-only Release package was generated at:

`artifacts/Phase3-WDC-SG_Portal_Clean_20261210_r2`

The package was not copied to `WDC-SERVER`. It excludes `appsettings.Development.json`, local publish/output folders, local upload folders, SQL/text payload artifacts, and legacy fallback configuration. Existing application static downloads remain because they are part of the current application content; their presence explains the large package size and should be reviewed before any transfer.

Verification performed:

- `dotnet publish ... -c Release` completed successfully.
- Package configuration scan found no old database/server/storage references.
- No secrets or target connection string were embedded; `appsettings.json` contains blank connection-string placeholders.
- Package file count: 347; approximate size: 776,524,988 bytes.
- SHA-256 `ServiceCore.dll`: `ED39C25677682AEBD24DC2810F0C4EEC2085BDCA1A87135A426753E245D730DB`.
- SHA-256 `ServiceCore.deps.json`: `B70BDBA6B7CDCE9DC60B42EC4331FCD7B5209DCFADE17566E8BEB9D4D81C348`.
- SHA-256 `appsettings.json`: `3331E17C4DC88FF80E58CF16DB9898931E4AFEDAB22D400A760671814CB366F8`.
- No IIS change, application start, or runtime verification was performed.

## Transfer result

- Destination: `\\WDC-SERVER\\SG_Portal`
- Key runtime files are present: `ServiceCore.dll`, `ServiceCore.deps.json`, `ServiceCore.runtimeconfig.json`, `web.config`, and `appsettings.json`.
- Remote hashes match the reviewed local package for `ServiceCore.dll`, `ServiceCore.deps.json`, and `appsettings.json`.
- The existing `wwwroot/downloads` catalog was excluded from completing this dashboard-focused transfer because it accounts for approximately 688 MB of retained legacy binaries. An earlier interrupted full-copy attempt may have left partial files there; no destination files were deleted.

## Runtime configuration blocker

The WDC directory was empty before transfer and had no existing configuration to preserve. The deployed `appsettings.json` is intentionally sanitized:

- `DefaultConnectionConfigured=false`
- `ConnectionFailover:Enabled=false`
- `DatabaseStartup:EnableSchemaInitialization=false`

The application is therefore not yet configured to connect to the existing `SG_Portal_DB`. A secure WDC environment setting for the approved database and a production JWT key must be supplied before starting the application. No credentials were written to the repository, package report, or deployment log.

## Verification status

- **PASS** — Release build completed with 0 errors.
- **PASS** — Default Debug build completed with 0 errors when directed to an isolated local output directory; the normal Debug output path was locked by the existing local preview process and was not interrupted.
- **PASS** — `dotnet test ServiceCore.slnx --no-restore --no-build -c Release` returned exit code 0; the solution emitted no test project/results, so this is not evidence of functional test coverage.
- **PASS** — `git diff --check` reported no whitespace errors; only normal line-ending warnings were emitted.
- **PARTIAL** — The workspace contains many pre-existing untracked publish/SQL/diagnostic artifacts. They were not deleted and are not part of the reviewed package input.
