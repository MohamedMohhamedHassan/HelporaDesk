# HelporaDesk Phase 1 Remaining Risks

## Status: PARTIAL

The approved source-level fixes compile, but the full security objective is not complete and no runtime/database testing was authorized.

### Credential exposure

Git history still contains earlier secret-bearing configuration and other secret-like patterns. Current configuration was sanitized, but history cleanup and credential rotation are not reversible source edits. Rotate affected credentials immediately and use a separately approved repository-history remediation plan.

### Authorization coverage

The permission filter now denies unmapped actions, but its controller/action map is still manually maintained. A complete endpoint-by-endpoint permission matrix review is still required for all MVC actions, APIs, SignalR hubs, exports, reports, and background workers.

`AdminController` still contains a legacy direct `User` parameter in an administrator-only edit action and should be converted to the same dedicated input model in a follow-up review.

Project and ticket resource ownership checks exist in multiple controller-specific paths but have not been proven uniformly for every read, write, export, attachment, API, and dashboard query.

### File isolation

New upload validation and task-download authorization were improved, but existing attachment paths and some ticket/static upload flows still depend on legacy `wwwroot` or shared-storage behavior. Existing files were intentionally not moved or deleted. A follow-up should introduce authenticated download services for every private file type and make new private storage canonical without relocating existing data in this phase.

### Monitoring APIs

Agent routes use a mixture of enrollment and per-agent keys. The new enrollment-key requirement must be provisioned securely and validated against the actual agent client rollout. No key was added to tracked configuration.

### Startup and data access

The legacy schema-repair/seed block is hard-disabled, but it remains in source and should eventually be moved into a separately reviewed operational tool. No database schema or data was changed by this phase.

### Dependency and code-quality warnings

The build reports an existing high-severity advisory for `Microsoft.AspNetCore.Authentication.Negotiate` 8.0.17 and numerous pre-existing nullable/quality warnings. Dependency upgrade compatibility must be tested before changing the package.

### Testing

No test project was present in the solution. `dotnet test` therefore executed no automated security tests. Runtime tests requiring authentication, seeded roles, files, SignalR, or database state remain pending.

