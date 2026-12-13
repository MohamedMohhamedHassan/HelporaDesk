# Phase 15 – ServiceCore TLS Resolution

## Status: BLOCKED

The public SQL certificate was inspected previously. Subject is `CN=MP-SERVER`; SAN includes `DNS: MP-SERVER` and `IP: 192.168.1.164`; validity is 2026-12-11 through 2028-12-11; issuer equals subject (self-signed). Local chain validation returns `CERT_E_UNTRUSTEDROOT`.

The name matches the configured SQL endpoints, but the chain is not trusted by this client. The WDC trust store and SQL Server service account's private-key access have not been verified. A public `.cer` file does not establish that the corresponding private key is installed on SQL Server.

No certificate, trust store, server, or SQL settings were changed. Do not bypass validation. Authorized administrators must establish trust on WDC through their approved certificate process and confirm the private key is installed and accessible to the SQL Server service account. Then verify certificate chain and hostname validation from WDC.
