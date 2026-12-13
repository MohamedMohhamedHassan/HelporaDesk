# Phase 5 – Redacted Secret Exposure Inventory

**Status: BLOCKED**

Values are intentionally omitted. Every discovered credential-bearing location must be treated as exposed until the owning administrator completes rotation and access review.

| Location class | Representative paths | Secret / exposure type | Status |
|---|---|---|---|
| Historical/publish configuration | `ServiceCore/publish/appsettings.json`, `publish/`, `publish_out/`, `publish_output/`, `dist_*`, `TempPublish_*`, `artifacts/` | SQL credentials, old endpoints, `TrustServerCertificate=True`, fallback aliases | UNSAFE; preserve for review, do not deploy |
| Synchronization/setup scripts | `Setup-MPServer-SQL.ps1`, `sync_*.ps1`, `Sync-*.ps1`, `transfer_all_data.ps1`, `import_data_to_mp.ps1` | SQL credentials and alternate server/database endpoints | UNSAFE; no execution authorized |
| Test/diagnostic files | `test_conn.cs`, `test_notification.cs`, `tools/Phase3.9Inspector/Program.cs` | SQL credentials or non-compliant certificate flags in test code | UNSAFE; isolate from release |
| SMTP configuration | `ServiceCore/verify_smtp.ps1`, `ServiceCore/Services/SmtpEmailService.cs` configuration inputs | SMTP credential material / secret-provider inputs | NEEDS REVIEW; rotate any value ever supplied to checked-in scripts |
| Active source configuration | `ServiceCore/appsettings.json` | No embedded password; explicit MP-SERVER/SG_Portal_DB target and TLS flags | SAFE for source, subject to release scan |
| Git history | 24 commits scanned; marker hits in all 24; 731 unique historical paths | Historical credentials, endpoints, snapshots, generated artifacts | UNSAFE historical exposure; no history rewrite performed |

The inventory is redacted and does not claim that deletion would make credentials safe. Existing artifacts and history were not deleted or rewritten.
