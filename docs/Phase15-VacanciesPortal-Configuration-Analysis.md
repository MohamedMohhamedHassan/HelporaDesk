# Phase 15 – VacanciesPortal Configuration Analysis

## Status: BLOCKED — requested target does not match source

Source configuration is `Server=MP-SERVER;Database=SG_Portal_DB`, with integrated security and strict TLS flags. Requested target is `db85912.public.databaseasp.net / db85912`. The mismatch is confirmed offline without printing credentials.

The source has no local connection fallback discovered in `Program.cs`; it reads `ConnectionStrings:DefaultConnection` and validates the exact MP-SERVER/SG_Portal_DB identity. No automatic retarget was made. Establish project/database ownership and obtain approval for a protected environment-specific configuration before changing this identity.

Project: `VacanciesPortal/VacanciesPortal.csproj`, target `net10.0`. DbContext: `VacanciesPortal.Data.VacanciesDbContext`. SQL Server provider registration is in `VacanciesPortal/Program.cs`.
