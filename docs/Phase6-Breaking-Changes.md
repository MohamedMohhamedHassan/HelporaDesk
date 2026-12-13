# Phase 6 – Breaking-Change Review

**Status: PARTIAL**

Microsoft’s [.NET 10 breaking-change guidance](https://learn.microsoft.com/en-us/dotnet/core/compatibility/10) and [ASP.NET Core 10 guidance](https://learn.microsoft.com/en-us/aspnet/core/breaking-changes/10/overview?view=aspnetcore-10.0) identify changes relevant to this application.

## Observed during build

- `ForwardedHeadersOptions.KnownNetworks` is obsolete under ASP.NET Core 10 (`ASPDEPR005`); the code should be reviewed for migration to `KnownIPNetworks` without weakening proxy trust boundaries.
- Existing nullable, Windows-platform, duplicate-using, and Razor warnings remain; they were not broadly refactored during the framework upgrade.

## Review items

- Authentication cookie/API redirect behavior for known API endpoints.
- Windows Negotiate behavior on Windows Server/IIS.
- Forwarded headers and proxy allow-list configuration.
- Data Protection EF provider behavior and key persistence.
- SignalR, background services, file upload/download, antiforgery, health checks, and exception handling.
- JSON/property-name conflict behavior and API contracts.

No runtime or live integration test was performed. No security control was removed to silence an upgrade warning.
