# Enterprise AD/GPO Permission Sync

Use this capability when ServiceCore needs to synchronize Microsoft Active Directory users, security groups, organizational units, group policy objects, and GPO-to-OU links into SQL Server.

## Runtime Behavior

- Scheduled sync runs every `ActiveDirectory:SyncIntervalMinutes` minutes.
- Manual sync is available from `Admin/Enterprise/SyncJobs` and `POST /api/admin/sync/start`.
- LDAP access is read-only.
- Synced AD security groups are converted into application roles.
- GPO and AD group mappings are converted into dynamic permission checks.

## Configuration

Configure the `ActiveDirectory` section in the server `appsettings.json`:

- `Enabled`
- `Domain`
- `LdapServer`
- `BaseDn`
- `Username`
- `Password`
- `UseSsl`
- `SyncIntervalMinutes`

Configure `Jwt:Key` with a production-grade secret before enabling JWT access.

## Admin Surfaces

- `Admin/Enterprise`
- `Admin/Enterprise/Users`
- `Admin/Enterprise/Groups`
- `Admin/Enterprise/GroupPolicies`
- `Admin/Enterprise/PermissionMapping`
- `Admin/Enterprise/PermissionDashboard`
- `Admin/Enterprise/PermissionMatrix`
- `Admin/Enterprise/SyncJobs`
- `Admin/Enterprise/AuditLogs`
- `Admin/Enterprise/Settings`

## Authorization

Dynamic authorization policies use `{Module}.{Action}` keys, such as:

- `UserManagement.Create`
- `Warehouse.Edit`
- `Finance.Approve`

Missing permissions deny by default. Admin users keep full access.
