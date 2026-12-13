# Phase 15 – ServiceCore Network and Authentication

## Status: BLOCKED

Offline source configuration pins ServiceCore to `192.168.1.164 / SG_Portal_DB`, with `Encrypt=True;TrustServerCertificate=False`. No explicit TCP port is configured. We did not probe or guess a port.

The SQL instance name, configured TCP port, TCP/IP status, firewall restriction to WDC-SERVER, and the approved execution identity/permissions remain unverified. No network, firewall, SQL setting, login, or permission was changed. No connection was attempted.

Required administrator confirmations: instance and port; TCP/IP enabled; network access limited to WDC-SERVER; approved least-privilege authentication; certificate validation succeeds on WDC. Then separately approve read-only schema/history inspection.
