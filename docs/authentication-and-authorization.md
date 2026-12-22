# Authentication and Authorization

## Authentication flows

Interactive MCP clients use OAuth 2.0 Authorization Code with PKCE (`S256`). The client redirects an authenticated user to `GET /connect/authorize` with its configured client ID, exact redirect URI, code challenge, and optional state. The endpoint issues a single-use code that expires after five minutes. Exchange it at `POST /connect/token` with `grant_type=authorization_code`, the same client ID and redirect URI, the code, and the code verifier.

Password grant is not supported. Service clients may use the separately configured `client_credentials` grant. Its client secret is distinct from the JWT signing secret and is bound to a fixed Identity user configured by `OAuth:ClientCredentials:UserId`.

`GET /connect/userinfo` requires a validated bearer token. JWT configuration is mandatory at application startup; there is no fallback signing secret.

Access tokens include their authorized client (`azp`) and scopes. MCP bearer tokens require the `mcp` scope. JWT validation checks the current Identity security stamp, so password/security-stamp changes invalidate previously issued tokens.

## Required configuration

Set secrets outside source control. Use user secrets for local development and Azure Key Vault or App Service settings in production.

- `Jwt:Secret`, `Jwt:Issuer`, `Jwt:Audience`, and `Jwt:ExpiryMinutes`
- `OAuth:AuthorizationCode:ClientId` and `OAuth:AuthorizationCode:RedirectUris`
- `OAuth:AuthorizationCode:Scopes` (normally `mcp`)
- `OAuth:ClientCredentials:ClientId`, `ClientSecret`, and `UserId` when service access is required
- Provider credentials under `Authentication:Google` and `Authentication:Microsoft`
- `Authentication:External:AllowedEmails` and/or `AllowedEmailDomains` to approve new external users

New users authenticated by an external provider are denied unless their email address or domain is allowlisted. Existing linked accounts can continue to sign in.

## Authorization boundaries

The default authorization policy requires authentication. Public MVC controllers explicitly use `[AllowAnonymous]`; all new endpoints must declare their intended access level.

`/mcp` requires the `McpAccess` policy. Administrator-only MCP operations are checked explicitly. House-owned MCP mutations require either Administrator access or a HouseLeader assignment for the target house. The reusable ownership rule is implemented by `IHouseAuthorizationService` in `SportsDay.Lib`.

Admin MVC controllers require the Administrator role. House leader MVC pages require authentication and verify the user’s house assignment before performing house-specific actions.

## SignalR

Public clients subscribe to receive-only updates at `/SportsHub`. They cannot invoke server broadcast methods. Staff broadcast commands are isolated at `/SportsHub/admin`, which requires the `McpAccess` policy.

## Operational guidance

Rotate JWT and OAuth client secrets regularly. Keep client redirect URIs exact and minimal. Sensitive paths (`/connect`, `/mcp`, and login) are rate limited and log rejected requests. Monitor denied MCP operations and token issuance failures. Test anonymous access, role denial, cross-house mutations, and PKCE verification whenever authorization code changes are made.
