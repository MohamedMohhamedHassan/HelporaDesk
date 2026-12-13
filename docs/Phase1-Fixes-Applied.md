# HelporaDesk Phase 1 Fixes Applied

## Configuration and secrets

- Removed secret values from `ServiceCore/appsettings.json`; connection, SMTP username/password, and sender values are now empty and must be supplied by environment variables or another secure provider.
- Added ignore rules for local appsettings variants, certificates, private keys, and backups.
- Removed the known JWT development-key fallback. The application now requires a secure `Jwt:Key` of at least 32 characters.
- Removed recipient addresses and message details from SMTP operational logs.

## Authentication and password migration

- Removed direct SHA-256 password helper methods from `Models/User.cs`.
- Added `Services/LegacyPasswordVerifier.cs` for fixed-time verification of existing legacy hashes only.
- Successful legacy login continues to upgrade the stored hash using ASP.NET Core `PasswordHasher<User>`; new passwords are never generated with SHA-256.
- Increased registration, invite-completion, profile-change, and administrator reset minimums to 12 characters where covered by this phase.
- Security stamps are refreshed during invite completion.

## Authorization and CSRF

- `PermissionFilter` now fails closed for unmapped authenticated MVC actions.
- Explicit anonymous endpoint metadata is honored, and logout remains available to every authenticated user.
- `SettingsApiController` is Admin-only, uses a request DTO, validates lengths, and requires antiforgery on writes.
- Added `MvcAntiforgeryFilter`, which validates non-read MVC requests without changing API authentication behavior.
- Monitoring debug endpoints now require Admin authorization.

## User management

- Added `UserCreateInputModel`, `UserEditInputModel`, `UserPasswordResetInputModel`, and `ProfileEditInputModel`.
- Users, Users Manager, and Profile no longer bind the `User` entity from form input.
- Role changes are restricted to Admin and validated against the roles table.
- Password hashes, security stamps, invitation tokens, activation state, and other internal fields are preserved by edit flows.
- User deletion is replaced with non-destructive deactivation in `UsersManagerController`.

## Files and resources

- Added `FileUploadSecurity` for allow-listed extensions, size checks, and common file-signature checks.
- Applied validation to ticket attachments, asset custody documents, task uploads, and chunked upload initialization.
- Chunked upload status/chunk/finalize operations are tied to the authenticated initiating user; task access is checked before initialization.
- Removed anonymous task attachment download and enforce parent-task access before serving the file.
- Existing files were not moved or deleted in this phase.

## Database/startup boundary

- No migration, SQL script, `EnsureCreated`, `Migrate`, or database seed operation was executed.
- Historical migrations remain unchanged.
- The existing legacy startup schema block remains only as unreachable source for later controlled extraction; its hard-disabled guard was not enabled.

