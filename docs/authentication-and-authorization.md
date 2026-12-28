# Authentication and authorization

## Authentication

The web application uses ASP.NET Core Identity with roles. Its cookie is the default authentication scheme; local accounts must have a confirmed account before sign-in. Google and Microsoft Account providers are registered only when both configured credentials are non-empty.

New external users are created only when their email address or domain appears in `Authentication:External:AllowedEmails` or `AllowedEmailDomains`. An existing linked account can sign in without being re-evaluated against that allowlist.

Each account has a `display_name` Identity claim. Administrators can create an account with only an email address; its user name then defaults to that email, and its display name defaults to the user name or email local part. Signed-in users can review their details at `GET /Account/Profile` and update the display name at `GET`/`POST /Account/ChangeDisplayName`; it is used by the navigation, public house-leader display, and OAuth name responses.

For time-bounded verification only, `Authentication:AllowAutomatedTestUserUntil` can enable fixed local test credentials until the configured local date and time: `admin@local` / `Admin` selects the first enabled Administrator; `houseleader@local` / `HouseLeader` selects the first enabled house leader without the Administrator role; and `user@local` / `Password123` selects the first enabled user without the Administrator role or a house-leader assignment. The feature fails closed when the setting is absent, invalid, or expired. Configure it only through secure environment settings and remove it as soon as verification completes.

The app also issues JWT access tokens for MCP and `userinfo` access. JWT startup configuration is mandatory: `Jwt:SecretKey` must be at least 32 characters, and issuer and audience must be set. Tokens include roles, `scope`, the authorized client (`azp`), and an Identity security-stamp claim. Validation rejects tokens after the corresponding user's security stamp changes.

## OAuth endpoints

| Endpoint | Access | Behaviour |
| --- | --- | --- |
| `GET /connect/authorize` | Authenticated Identity user | Validates a registered client and displays an explicit Allow/Deny consent screen before issuing an authorization code. Requires an exact registered redirect URI and PKCE `S256`. |
| `POST /connect/authorize` | Authenticated Identity user | Anti-forgery-protected consent decision. Every decision is retained for audit; granted codes are hashed, single-use, and expire after five minutes. |
| `POST /connect/register` | Anonymous, rate limited | RFC 7591 dynamic client registration for public PKCE clients. Accepts `client_name`, `redirect_uris`, `authorization_code`, and optional `refresh_token`. |
| `POST /connect/token` | Anonymous | Accepts `authorization_code` plus code verifier, rotated `refresh_token`, or registered `client_credentials`. Password grant is unsupported. |
| `GET /connect/userinfo` | JWT bearer token | Returns the current Identity user's identifier, name, email, confirmation state, and roles. |

OAuth clients, authorization-code hashes, refresh-token hashes, and consent decisions are database-backed. Startup migrates and seeds the legacy `OAuth:AuthorizationCode` and `OAuth:ClientCredentials` settings into the client table when no matching client exists. Dynamic registrations are public clients only (`token_endpoint_auth_method: none`), require PKCE, and allow only HTTPS or loopback HTTP redirect URIs without fragments. They may request `authorization_code` and `refresh_token`; refresh tokens are single-use, rotated on redemption, and expire after 30 days. A supplied RFC 7591 `client_name` is stored and shown on the consent page. The service client's secret must be distinct from the JWT signing secret.

## Authorization boundaries

The fallback policy requires authentication. Public MVC controllers explicitly opt out with `[AllowAnonymous]`. The Admin area inherits `AdminBaseController`, which requires the `Administrator` role. The HouseLeader area requires authentication and checks its own house-leader assignment before house-specific changes.

`/mcp` and `/SportsHub/admin` require `McpAccess`: an authenticated user in `Administrator`, `Judge`, `Scorekeeper`, or `HouseLeader`; bearer callers must also have the `mcp` scope. Individual MCP mutations add administrator or house-ownership checks.

MCP clients discover authentication through `GET /.well-known/oauth-protected-resource` (or `/.well-known/oauth-protected-resource/mcp`) and `GET /.well-known/oauth-authorization-server`. Unauthenticated requests to `/mcp` return `401 Unauthorized` with a `WWW-Authenticate` protected-resource metadata link; they are never redirected to the HTML login page. The endpoint supports Streamable HTTP POST requests and authenticated GET event streams for initialize-handshake clients.

`/SportsHub` is anonymous and has no callable broadcast methods. Staff broadcast commands are on `/SportsHub/admin`, which requires `McpAccess`.

## Operations

Store secrets in user secrets locally and Azure Key Vault or App Service settings in production. The application rate-limits `/connect`, `/mcp`, and `/Account/Login` by client IP (30 requests per minute); all other paths share a 1,000-request-per-minute partition. Review [security operations](security-operations.md) for monitoring and incident handling.
