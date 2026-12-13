# Phase 3 – WDC-SERVER Environment Configuration

Status: **TEMPLATE ONLY – secrets not populated**

The following values must be supplied by the WDC-SERVER secret/configuration provider. Do not commit actual values or place them in a shared package.

```text
ASPNETCORE_ENVIRONMENT=Production
ConnectionFailover__Enabled=false
ConnectionStrings__DefaultConnection=<approved MP-SERVER / SG_Portal_DB secret>
ConnectionStrings__VacanciesConnection=<approved target-only value, or an explicit decision that this feature is disabled>
Jwt__Key=<secure random key, at least 32 characters>
DatabaseStartup__EnableSchemaInitialization=false
Storage__PhysicalSharedPath=<approved WDC storage path>
Storage__CanonicalSharedPath=<approved canonical WDC storage path>
Storage__FallbackUploadPath=<approved local fallback path, if permitted>
Storage__NodeSharePath=<approved WDC node path, if required>
ActiveDirectory__Enabled=<approved value>
ActiveDirectory__Server=<approved AD endpoint>
```

`ConnectionFailover:Enabled=false` is intentional for the single approved database target. No old database connection may be supplied under any fallback key. If a separate vacancies database is required, it must be approved and target-specific before deployment.

## Prohibited package content

- Passwords, tokens, JWT keys, certificates, `.pfx` files, or private keys.
- Old database names, old server names, old public URLs, or old storage shares.
- Existing `publish`/`dist` artifacts from prior deployments.
