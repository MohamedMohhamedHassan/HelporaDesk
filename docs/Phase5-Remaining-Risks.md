# Phase 5 – Remaining Risks

**Overall status: BLOCKED**

1. Existing publish/deployment artifacts and Git history contain exposed credentials and old endpoints. They remain preserved and must not be deployed.
2. Credential rotation has not been performed and requires separate approval.
3. New release artifact has not yet been built and scanned.
4. Live certificate hostname, chain, expiry, EKU, private-key ACL, SQL Force Encryption, and TLS 1.2 negotiation are unverified.
5. WDC-SERVER fixed IP, firewall allow/deny rules, SQL listener port, and SQL access controls are unverified.
6. Database identity, least privilege, secret-store access, and audit logging are unverified.
7. TDE, Always Encrypted, Data Protection key protection/recovery, backup, and restore controls remain open from Phase 4.
8. Existing database records, password hashes, and production behavior were not accessed or tested.
9. The local database authentication path is application authentication against the selected context; it is not a database endpoint fallback, but its production behavior remains unverified.
10. No source test can establish network isolation or server compatibility; infrastructure evidence is still required.

## Final decision by Phase 5 requirement

| Area | Decision |
|---|---|
| Endpoint fallback removal | PARTIAL – active source remediated; build/test pending |
| Secret exposure inventory | PASS for redacted inventory; BLOCKED for exposure remediation |
| Credential rotation | NOT RUN |
| Secure SQL configuration | PARTIAL – static controls added; live validation pending |
| Artifact remediation | BLOCKED – old artifacts preserved and not deployable |
| Automated tests | NOT RUN at drafting time |
| Production deployment readiness | BLOCKED |
