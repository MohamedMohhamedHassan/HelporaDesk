# Phase 12 – Certificate Verification

Decision: **BLOCKED — identity matches, trust is not established**

The supplied public certificate `SQLServer-TLS-F10E81ABDD762173BA5172EECF48AF86B212808C.cer` was inspected locally on 2026-12-13. No SQL connection was attempted.

| Property | Observed evidence |
|---|---|
| Subject | `CN=MP-SERVER` |
| SAN | `DNS: MP-SERVER`; `IP: 192.168.1.164` |
| Issuer | `CN=MP-SERVER` (self-signed) |
| Validity | 2026-12-11 18:11:47 UTC through 2028-12-11 18:21:46 UTC |
| Private key in supplied file | No; the supplied artifact is a public `.cer` certificate |
| Chain validation on this workstation | Failed with `CERT_E_UNTRUSTEDROOT`; it is not trusted by this client |
| Approved client hostname identity match | SAN covers both `MP-SERVER` and `192.168.1.164` |

The certificate name matches the configured server identities, but trust is not established. The SQL Server service account's installed certificate/private-key availability and the WDC trust store were not inspected. The WDC client must trust this certificate through an approved certificate trust process before SQL TLS can succeed.

Required administrator evidence:

- Confirm on WDC that the certificate (or its issuing root, if replaced with a CA-issued certificate) is trusted and validates successfully.
- Confirm on MP-SERVER that the certificate private key is installed and accessible to the SQL Server service account; do not export the private key.
- If a different certificate is deployed, re-check its SAN, validity, issuer, and chain against the exact client connection name.

Required application policy remains `Encrypt=True;TrustServerCertificate=False`. Certificate validation was not disabled and no connection was attempted.
