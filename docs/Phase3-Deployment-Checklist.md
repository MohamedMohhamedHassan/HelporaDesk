# Phase 3 – WDC-SERVER Deployment Checklist

Status: **PARTIAL / DASHBOARD PACKAGE TRANSFERRED**

## Before transfer

- [ ] Confirm the source commit and review all local modifications.
- [ ] Remove unrelated untracked publish/SQL artifacts from the release input; do not delete them from the workspace without separate authorization.
- [ ] Confirm `dotnet build` and available tests pass.
- [ ] Confirm target-only connection settings are ready in secure host configuration.
- [ ] Confirm `DatabaseStartup:EnableSchemaInitialization=false`.
- [ ] Confirm no automatic `Database.Migrate`, `EnsureCreated`, or seed operation will run at startup.
- [ ] Obtain explicit approval for the reviewed database SQL separately.

## Local verification completed

- [x] Release build completed with 0 errors (warnings remain; see test report).
- [x] Available test command completed with exit code 0; no test output/project results were reported by the solution.
- [x] Local package generated at `artifacts/Phase3-WDC-SG_Portal_Clean_20261210_r2`.
- [x] Package configuration scan found no old target references and no development configuration file.
- [x] Historical migration files were not changed.

## WDC-SERVER preparation

- [ ] Install/verify .NET 8 Hosting Bundle.
- [ ] Create `\\WDC-SERVER\\SG_Portal` with approved ACLs.
- [ ] Create the approved storage and log directories.
- [ ] Configure HTTPS and IIS application pool.
- [ ] Configure environment variables/secret provider.
- [ ] Confirm WDC-SERVER can reach only the approved `MP-SERVER / SG_Portal_DB` target.

## Transfer and validation

- [ ] Obtain explicit deployment approval.
- [x] Copy the reviewed dashboard/runtime package to `\\WDC-SERVER\\SG_Portal` (completion of `wwwroot/downloads` was excluded; an earlier interrupted attempt may have left partial files; no files were deleted).
- [x] Verify key file hashes after transfer.
- [ ] Start/recycle IIS only under the approved change window.
- [ ] Verify `/health`, authentication, SignalR, uploads, and logs.
- [ ] Verify no old server/database fallback appears in effective configuration.
- [ ] Monitor errors and rollback using the approved package/backup procedure.

## Remaining transfer actions

- [ ] Configure `ConnectionStrings__DefaultConnection` securely for the existing `SG_Portal_DB`.
- [ ] Configure a secure production `Jwt__Key`.
- [ ] Transfer the excluded legacy `wwwroot/downloads` catalog, if that functionality is required.
- [ ] Verify .NET 8 Hosting Bundle, IIS site, ACLs, storage, and HTTPS.
- [ ] Start IIS and perform runtime verification under a separate approval.
