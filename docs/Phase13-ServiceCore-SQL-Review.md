# Phase 13 – ServiceCore SQL Review

## Status: BLOCKED – SQL was not generated or executed

Target identity from source: SQL Server `192.168.1.164`, logical name `MP-SERVER`, database `SG_Portal_DB`. Configuration requires `Encrypt=True;TrustServerCertificate=False`.

The supplied certificate SAN matches `MP-SERVER` and `192.168.1.164`, but it is self-signed and the local chain validation failed with `CERT_E_UNTRUSTEDROOT`. WDC trust and SQL Server private-key access are unverified. SQL instance, TCP port, TCP/IP status, firewall restriction, and authentication were not verified.

Offline inventory found 37 ServiceCore migration classes, latest `20261209100000_AddAppendOnlyAccessHistorySafe`. There is no verified applied migration baseline or target migration range. A deployment script cannot safely be generated for an unknown range.

Historical migration source includes destructive operations, including `DropTable`, `DropColumn`, and raw SQL containing `DELETE FROM` (for example, `20260714210500_AddProjectTaskUpdatedAtAndReportPermission` and `20260726190000_AddAIChatPermission`). These operations require per-migration Up-script review and must not be applied under the non-destructive data policy.

No connection, SQL script execution, data change, or migration occurred. Keep this database blocked until chain trust, network/authentication evidence, applied history, and verified backup/recovery are supplied; then generate and review exact SQL before separate execution authorization.
