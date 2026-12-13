# HelporaDesk Phase 1 Security Audit

## Scope and safety boundary

This phase was source-only. No database connection, SQL execution, EF migration, application startup, publish, deployment, IIS change, or server configuration change was performed.

Historical migration files were not modified.

## Findings

| Severity | Affected area | Root cause | Result |
| --- | --- | --- | --- |
| Critical | `ServiceCore/appsettings.json`; repository history | Connection, SMTP, and API configuration had been stored in tracked configuration/history. | Current configuration was sanitized. Historical exposure remains and requires credential rotation and a separately approved history-remediation procedure. |
| High | `Program.cs` JWT registration | A development signing-key fallback could allow startup with a known key. | Startup now requires `Jwt:Key` from secure configuration and rejects missing/short keys. |
| High | `SettingsApiController` | Settings read/write endpoints did not require an administrator or antiforgery validation. | Controller is Admin-only, write input uses a DTO, and POST requires an antiforgery token. |
| High | `PermissionFilter` | Unmapped controller/action pairs returned an empty feature key and could pass for authenticated users. | Unknown actions now return 403; anonymous metadata and logout are handled explicitly. |
| High | User management controllers | Several actions accepted the `User` entity directly, allowing overposting of internal fields. | Create/edit/profile flows use dedicated input models and server-side role validation. `PasswordHash`, security stamps, activity fields, and activation state are not bound from these forms. |
| Critical | `UsersManagerController.Delete` | The action could remove a user and related records. | It now performs non-destructive deactivation only and retains all user/history records. |
| High | `TasksController.DownloadAttachmentPublic` | A public, antiforgery-exempt download endpoint exposed attachment files by ID. | Anonymous access was removed; task access and permission filtering are required, with non-disclosure `404` behavior. |
| High | Upload paths | Upload validation was primarily extension/size based and chunk sessions were not consistently tied to the initiating user. | New shared validation checks extension/signature/size; chunk sessions require the initiating authenticated user and task access. |
| High | `MonitoringApiController` debug routes | The whole controller was anonymous, including debug and relay operations. | Debug routes require Admin. Agent enrollment now requires a configured `X-Agent-Enrollment-Key`; agent data routes still use their existing agent-key protocol. |
| Medium | MVC state-changing actions | Antiforgery coverage was inconsistent. | A global MVC-only antiforgery filter was added; API behavior is left to explicit API authentication/protocols. |
| Medium | SMTP service | Missing configuration fell back to a known mailbox identity and logs included recipient details. | Email delivery now fails closed when credentials are absent and logs only aggregate recipient counts. |
| Medium | Password handling | The entity exposed SHA-256 generation/verification helpers. | SHA-256 generation was removed from `User`; a fixed-time legacy verifier exists only for one-time login upgrade to `PasswordHasher`. |
| Medium | Startup initialization | A large legacy schema/seed block remained in `Program.cs`. | It is hard-disabled by `LegacyStartupDatabaseInitializationEnabled() => false`; no migration or automatic schema write is executed during startup. |

## Required follow-up

Rotate every credential/API key/certificate that has ever been committed. Do not place replacement values in this repository. Repository-history removal, if required, must be handled as a separately approved history rewrite with coordination for all clones.

