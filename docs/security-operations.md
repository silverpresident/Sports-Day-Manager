# Security Operations

## Events to monitor

Send application logs to Application Insights and alert on the following structured events:

- OAuth token issuance failures, invalid grants, and authorization-code validation failures.
- JWT validation failures and security-stamp rejection events.
- Rate-limit rejections on `/connect`, `/mcp`, and login paths.
- Denied MCP administrator and house-ownership operations.

Create an alert for repeated failures from the same source over five minutes and an urgent alert for a successful token issued after repeated failures.

## Credential incident procedure

1. Disable or rotate the affected OAuth client secret or JWT signing key in Key Vault.
2. Update the App Service setting and restart/slot-swap the application.
3. For affected users, update their Identity security stamp to invalidate existing bearer tokens.
4. Review OAuth and MCP audit logs for the exposure interval.
5. Remove unauthorized external account links or role assignments, then document the incident and remediation.

## Routine operations

- Review external-login allowlists and registered redirect URIs quarterly.
- Rotate OAuth client credentials and JWT keys on a documented schedule.
- Review service identities and their roles/scopes quarterly.
- Run dependency vulnerability scanning in CI and triage any high-severity finding before deployment.
