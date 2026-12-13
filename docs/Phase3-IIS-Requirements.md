# Phase 3 – IIS Requirements for WDC-SERVER

Status: **NOT APPLIED**

## Required host

- Windows Server `WDC-SERVER`.
- .NET 8 ASP.NET Core Hosting Bundle installed and patched to the approved runtime.
- IIS with the ASP.NET Core Module v2.
- Application Pool: `No Managed Code`, 64-bit, dedicated identity, and an approved recycling policy.
- Site/application root: `\\WDC-SERVER\\SG_Portal`.

## Permissions

Grant the application-pool identity only the permissions required to:

- Read and execute the published application directory.
- Read configuration injected by the host.
- Write logs to the approved log directory.
- Read/write the explicitly approved upload/storage directory.

Do not grant write access to the application binaries or source tree.

## Networking and platform

- Allow WDC-SERVER to reach `MP-SERVER` on the approved SQL Server port.
- Configure HTTPS certificate/binding separately through the infrastructure change process.
- Enable WebSockets if SignalR requires it.
- Preserve cookie, JWT, and Windows Negotiate authentication requirements.
- Confirm reverse-proxy headers, request limits, upload limits, idle timeout, and process startup timeout.

## Health and operations

- `/health` exists in source and is anonymous; expose it only through the approved site binding and monitoring path.
- Keep stdout logging disabled in normal operation unless troubleshooting is approved.
- Configure structured application logging and log retention.
- Configure backup/restore procedures for the database separately; the web deployment must not run migrations.
