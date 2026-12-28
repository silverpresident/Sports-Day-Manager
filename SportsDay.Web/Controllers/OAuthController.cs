using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Caching.Memory;
using SportsDay.Lib.Models;

namespace SportsDay.Web.Controllers
{
    [ApiController]
    [Route("connect")]
    public class OAuthController : ControllerBase
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<OAuthController> _logger;
        private readonly IMemoryCache _cache;

        public OAuthController(
            UserManager<IdentityUser> userManager,
            IConfiguration configuration,
            ILogger<OAuthController> logger,
            IMemoryCache cache)
        {
            _userManager = userManager;
            _configuration = configuration;
            _logger = logger;
            _cache = cache;
        }

        /// <summary>
        /// Returns OAuth protected-resource metadata for MCP clients.
        /// </summary>
        [HttpGet("/.well-known/oauth-protected-resource")]
        [HttpGet("/.well-known/oauth-protected-resource/mcp")]
        [AllowAnonymous]
        public IActionResult ProtectedResourceMetadata()
        {
            var origin = $"{Request.Scheme}://{Request.Host}";
            return Ok(new
            {
                resource = $"{origin}/mcp",
                authorization_servers = new[] { origin },
                scopes_supported = new[] { "mcp" },
                bearer_methods_supported = new[] { "header" }
            });
        }

        /// <summary>
        /// Returns OAuth authorization-server metadata used by MCP clients.
        /// </summary>
        [HttpGet("/.well-known/oauth-authorization-server")]
        [AllowAnonymous]
        public IActionResult AuthorizationServerMetadata()
        {
            var origin = $"{Request.Scheme}://{Request.Host}";
            return Ok(new
            {
                issuer = origin,
                authorization_endpoint = $"{origin}/connect/authorize",
                token_endpoint = $"{origin}/connect/token",
                response_types_supported = new[] { "code" },
                grant_types_supported = new[] { "authorization_code", "client_credentials" },
                code_challenge_methods_supported = new[] { "S256" },
                scopes_supported = new[] { "mcp" }
            });
        }

        /// <summary>
        /// OAuth 2.0 authorization endpoint for authorization-code clients using PKCE.
        /// </summary>
        [HttpGet("authorize")]
        [Authorize]
        public async Task<IActionResult> Authorize(
            string response_type,
            string client_id,
            string redirect_uri,
            string code_challenge,
            string code_challenge_method,
            string? scope = null,
            string? state = null)
        {
            if (!string.Equals(response_type, "code", StringComparison.Ordinal) ||
                !string.Equals(code_challenge_method, "S256", StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(code_challenge) ||
                !IsAuthorizationClientValid(client_id, redirect_uri) ||
                !AreRequestedScopesValid(scope, "OAuth:AuthorizationCode:Scopes"))
            {
                return BadRequest(new { error = "invalid_request", error_description = "Invalid authorization-code request." });
            }

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var code = CreateRandomToken();
            _cache.Set(GetAuthorizationCodeCacheKey(code), new AuthorizationCodeGrant(userId, client_id, redirect_uri, code_challenge, NormalizeScopes(scope)), TimeSpan.FromMinutes(5));
            _logger.LogInformation("Authorization code issued for client {ClientId} and user {UserId}", client_id, userId);

            var separator = redirect_uri.Contains('?') ? "&" : "?";
            var location = $"{redirect_uri}{separator}code={Uri.EscapeDataString(code)}";
            if (!string.IsNullOrEmpty(state))
            {
                location += $"&state={Uri.EscapeDataString(state)}";
            }

            return Redirect(location);
        }

        /// <summary>
        /// OAuth 2.0 Token Endpoint
        /// Supports grant_type=authorization_code with PKCE and grant_type=client_credentials.
        /// </summary>
        [HttpPost("token")]
        [AllowAnonymous]
        [Consumes("application/x-www-form-urlencoded")]
        public async Task<IActionResult> Token([FromForm] TokenRequestForm? formModel)
        {
            try
            {
                string? grantType = formModel?.grant_type;
                string? clientId = formModel?.client_id;
                string? clientSecret = formModel?.client_secret;

                _logger.LogInformation("OAuth token requested with grant_type: {GrantType}", grantType);

                if (grantType == "authorization_code")
                {
                    if (string.IsNullOrWhiteSpace(formModel?.code) ||
                        string.IsNullOrWhiteSpace(formModel.code_verifier) ||
                        !IsAuthorizationClientValid(clientId, formModel.redirect_uri))
                    {
                        return BadRequest(new { error = "invalid_request", error_description = "Invalid authorization-code request." });
                    }

                    var cacheKey = GetAuthorizationCodeCacheKey(formModel.code);
                    if (!_cache.TryGetValue(cacheKey, out AuthorizationCodeGrant? grant))
                    {
                        return BadRequest(new { error = "invalid_grant", error_description = "Authorization code is invalid or expired." });
                    }
                    _cache.Remove(cacheKey);

                    if (grant == null ||
                        !string.Equals(grant.ClientId, clientId, StringComparison.Ordinal) ||
                        !string.Equals(grant.RedirectUri, formModel.redirect_uri, StringComparison.Ordinal) ||
                        !CryptographicOperations.FixedTimeEquals(
                            Encoding.ASCII.GetBytes(grant.CodeChallenge),
                            Encoding.ASCII.GetBytes(CreateCodeChallenge(formModel.code_verifier))))
                    {
                        return BadRequest(new { error = "invalid_grant", error_description = "Authorization code validation failed." });
                    }

                    var user = await _userManager.FindByIdAsync(grant.UserId);
                    if (user == null)
                    {
                        return BadRequest(new { error = "invalid_grant", error_description = "Authorization-code user no longer exists." });
                    }
                    var tokenResponse = await GenerateJwtTokenAsync(user, grant.ClientId, grant.Scopes);
                    return Ok(tokenResponse);
                }
                else if (grantType == "client_credentials")
                {
                    var configuredClientId = _configuration["OAuth:ClientCredentials:ClientId"];
                    var configuredSecret = _configuration["OAuth:ClientCredentials:ClientSecret"];
                    var configuredUserId = _configuration["OAuth:ClientCredentials:UserId"];
                    var configuredScopes = NormalizeScopes(_configuration["OAuth:ClientCredentials:Scopes"]);
                    if (string.IsNullOrWhiteSpace(configuredClientId) ||
                        string.IsNullOrWhiteSpace(configuredSecret) ||
                        !string.Equals(clientId, configuredClientId, StringComparison.Ordinal) ||
                        clientSecret == null ||
                        !FixedTimeEquals(clientSecret, configuredSecret))
                    {
                        return BadRequest(new { error = "invalid_client", error_description = "Invalid client credentials" });
                    }

                    if (string.IsNullOrWhiteSpace(configuredUserId))
                    {
                        _logger.LogError("OAuth client credentials user identity is not configured.");
                        return StatusCode(500, new { error = "server_error", error_description = "Service identity is not configured" });
                    }

                    var user = await _userManager.FindByIdAsync(configuredUserId);

                    if (user == null)
                    {
                        return BadRequest(new { error = "invalid_client", error_description = "System user not found" });
                    }

                    var tokenResponse = await GenerateJwtTokenAsync(user, configuredClientId, configuredScopes);
                    return Ok(tokenResponse);
                }
                else
                {
                    return BadRequest(new { error = "unsupported_grant_type", error_description = $"Grant type '{grantType}' is not supported" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing OAuth token request");
                return StatusCode(500, new { error = "server_error", error_description = "An error occurred issuing token" });
            }
        }

        /// <summary>
        /// OAuth 2.0 UserInfo Endpoint
        /// </summary>
        [HttpGet("userinfo")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> UserInfo()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Unauthorized();
            }

            var userId = _userManager.GetUserId(User) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            var roles = await _userManager.GetRolesAsync(user);
            var displayName = await GetDisplayNameAsync(user);

            return Ok(new
            {
                sub = user.Id,
                name = displayName,
                email = user.Email,
                email_verified = user.EmailConfirmed,
                roles = roles
            });
        }

        private async Task<TokenResponseModel> GenerateJwtTokenAsync(IdentityUser user, string clientId, string scopes)
        {
            var jwtSecret = _configuration["Jwt:SecretKey"]
                ?? throw new InvalidOperationException("Jwt:SecretKey must be configured.");
            var jwtIssuer = _configuration["Jwt:Issuer"]
                ?? throw new InvalidOperationException("Jwt:Issuer must be configured.");
            var jwtAudience = _configuration["Jwt:Audience"]
                ?? throw new InvalidOperationException("Jwt:Audience must be configured.");
            var expiryMinutes = double.TryParse(_configuration["Jwt:ExpiryMinutes"], out var exp) ? exp : 480;

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var roles = await _userManager.GetRolesAsync(user);
            var securityStamp = await _userManager.GetSecurityStampAsync(user);
            var displayName = await GetDisplayNameAsync(user);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, displayName),
                new Claim(UserDisplayName.ClaimType, displayName),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
                new Claim("azp", clientId),
                new Claim("scope", scopes),
                new Claim("sst", securityStamp),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var expires = DateTime.UtcNow.AddMinutes(expiryMinutes);

            var token = new JwtSecurityToken(
                issuer: jwtIssuer,
                audience: jwtAudience,
                claims: claims,
                expires: expires,
                signingCredentials: creds
            );

            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtString = tokenHandler.WriteToken(token);

            return new TokenResponseModel
            {
                access_token = jwtString,
                token_type = "Bearer",
                expires_in = (int)(expiryMinutes * 60),
                user_id = user.Id,
                username = displayName,
                roles = roles
            };
        }

        private bool IsAuthorizationClientValid(string? clientId, string? redirectUri)
        {
            var configuredClientId = _configuration["OAuth:AuthorizationCode:ClientId"];
            var redirectUris = _configuration.GetSection("OAuth:AuthorizationCode:RedirectUris").Get<string[]>() ?? [];
            return !string.IsNullOrWhiteSpace(configuredClientId) &&
                   string.Equals(clientId, configuredClientId, StringComparison.Ordinal) &&
                   !string.IsNullOrWhiteSpace(redirectUri) &&
                   redirectUris.Contains(redirectUri, StringComparer.Ordinal);
        }

        private static string GetAuthorizationCodeCacheKey(string code) => $"oauth:authorization-code:{code}";

        private static string CreateRandomToken() => Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

        private static string CreateCodeChallenge(string verifier) => Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

        private static string Base64UrlEncode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private bool AreRequestedScopesValid(string? requestedScopes, string configurationPath)
        {
            var allowedScopes = _configuration.GetSection(configurationPath).Get<string[]>() ?? ["mcp"];
            return NormalizeScopes(requestedScopes).Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .All(scope => allowedScopes.Contains(scope, StringComparer.Ordinal));
        }

        private static string NormalizeScopes(string? scopes) => string.Join(' ', (scopes ?? "mcp").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal));

        private static bool FixedTimeEquals(string suppliedSecret, string configuredSecret) =>
            CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(suppliedSecret), Encoding.UTF8.GetBytes(configuredSecret));

        private async Task<string> GetDisplayNameAsync(IdentityUser user)
        {
            var displayName = (await _userManager.GetClaimsAsync(user))
                .FirstOrDefault(claim => claim.Type == UserDisplayName.ClaimType)?.Value;
            return string.IsNullOrWhiteSpace(displayName)
                ? UserDisplayName.CreateDefault(user.UserName, user.Email)
                : displayName;
        }
    }

    internal sealed record AuthorizationCodeGrant(string UserId, string ClientId, string RedirectUri, string CodeChallenge, string Scopes);

    public class TokenRequestForm
    {
        public string? grant_type { get; set; }
        public string? client_id { get; set; }
        public string? client_secret { get; set; }
        public string? code { get; set; }
        public string? redirect_uri { get; set; }
        public string? code_verifier { get; set; }
    }

    public class TokenResponseModel
    {
        public string access_token { get; set; } = string.Empty;
        public string token_type { get; set; } = "Bearer";
        public int expires_in { get; set; }
        public string user_id { get; set; } = string.Empty;
        public string username { get; set; } = string.Empty;
        public IList<string> roles { get; set; } = new List<string>();
    }
}
