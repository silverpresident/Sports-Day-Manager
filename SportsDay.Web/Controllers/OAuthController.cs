using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.Tokens;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Web.Models;

namespace SportsDay.Web.Controllers;

/// <summary>Provides OAuth authorization, token, discovery, and dynamic client-registration endpoints.</summary>
[ApiController]
[Route("connect")]
public class OAuthController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OAuthController> _logger;
    private readonly IOAuthClientService _oauthClientService;

    /// <summary>Initializes the controller.</summary>
    public OAuthController(UserManager<IdentityUser> userManager, IConfiguration configuration, ILogger<OAuthController> logger, IOAuthClientService oauthClientService)
    {
        _userManager = userManager;
        _configuration = configuration;
        _logger = logger;
        _oauthClientService = oauthClientService;
    }

    /// <summary>Returns OAuth protected-resource metadata for MCP clients.</summary>
    [HttpGet("/.well-known/oauth-protected-resource")]
    [HttpGet("/.well-known/oauth-protected-resource/mcp")]
    [AllowAnonymous]
    public IActionResult ProtectedResourceMetadata()
    {
        var origin = GetOrigin();
        return Ok(new { resource = $"{origin}/mcp", authorization_servers = new[] { origin }, scopes_supported = new[] { "mcp" }, bearer_methods_supported = new[] { "header" } });
    }

    /// <summary>Returns OAuth authorization-server metadata used by MCP clients.</summary>
    [HttpGet("/.well-known/oauth-authorization-server")]
    [AllowAnonymous]
    public IActionResult AuthorizationServerMetadata()
    {
        var origin = GetOrigin();
        return Ok(new
        {
            issuer = origin,
            authorization_endpoint = $"{origin}/connect/authorize",
            token_endpoint = $"{origin}/connect/token",
            registration_endpoint = $"{origin}/connect/register",
            response_types_supported = new[] { "code" },
            grant_types_supported = new[] { "authorization_code", "refresh_token", "client_credentials" },
            token_endpoint_auth_methods_supported = new[] { "none", "client_secret_post" },
            code_challenge_methods_supported = new[] { "S256" },
            scopes_supported = new[] { "mcp" }
        });
    }

    /// <summary>Registers a public OAuth client according to RFC 7591.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] DynamicClientRegistrationRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.token_endpoint_auth_method) && !string.Equals(request.token_endpoint_auth_method, "none", StringComparison.Ordinal))
        {
            return BadRequest(new { error = "invalid_client_metadata", error_description = "Only public PKCE clients are supported by dynamic registration." });
        }

        if (request.grant_types is { Length: > 0 } && (!request.grant_types.Contains("authorization_code", StringComparer.Ordinal) || !request.grant_types.All(type => type is "authorization_code" or "refresh_token")) || request.response_types is { Length: > 0 } && !request.response_types.All(type => type == "code"))
        {
            return BadRequest(new { error = "invalid_client_metadata", error_description = "Only authorization_code and refresh_token grants with the code response type are supported." });
        }

        try
        {
            var client = await _oauthClientService.RegisterPublicClientAsync(request.client_name, request.redirect_uris, request.grant_types, request.scope);
            return Created($"/connect/register/{Uri.EscapeDataString(client.ClientId)}", ToRegistrationResponse(client));
        }
        catch (ArgumentException)
        {
            return BadRequest(new { error = "invalid_redirect_uri", error_description = "Supply valid HTTPS or loopback redirect URIs without fragments." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering dynamic OAuth client");
            return StatusCode(500, new { error = "server_error", error_description = "Unable to register the client." });
        }
    }

    /// <summary>Shows the explicit user-consent screen for a valid OAuth authorization request.</summary>
    [HttpGet("authorize")]
    [Authorize]
    public async Task<IActionResult> Authorize(string response_type, string client_id, string redirect_uri, string code_challenge, string code_challenge_method, string? scope = null, string? state = null)
    {
        var client = await ValidateAuthorizationRequestAsync(response_type, client_id, redirect_uri, code_challenge, code_challenge_method, scope);
        if (client == null)
        {
            _logger.LogWarning("OAuth authorization request was invalid for client {ClientId}", client_id);
            return BadRequest(new { error = "invalid_request", error_description = "Invalid authorization-code request." });
        }

        _logger.LogInformation("OAuth consent screen displayed for client {ClientId} and user {UserId}", client_id, _userManager.GetUserId(User));

        return View("Consent", new AuthorizationConsentViewModel
        {
            response_type = response_type,
            client_id = client_id,
            redirect_uri = redirect_uri,
            code_challenge = code_challenge,
            code_challenge_method = code_challenge_method,
            scope = NormalizeScopes(scope),
            state = state,
            ClientDisplayName = string.IsNullOrWhiteSpace(client.ClientName) ? client.ClientId : client.ClientName
        });
    }

    /// <summary>Records the user's explicit OAuth consent decision.</summary>
    [HttpPost("authorize")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AuthorizeConsent([FromForm] AuthorizationConsentViewModel request)
    {
        var client = await ValidateAuthorizationRequestAsync(request.response_type, request.client_id, request.redirect_uri, request.code_challenge, request.code_challenge_method, request.scope);
        if (client == null) return BadRequest(new { error = "invalid_request", error_description = "Invalid authorization-code request." });

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var isGranted = string.Equals(request.decision, "allow", StringComparison.Ordinal);
        _logger.LogInformation("OAuth consent decision {Decision} recorded for client {ClientId} and user {UserId}", isGranted ? "granted" : "denied", client.ClientId, userId);
        var code = await _oauthClientService.RecordConsentAndCreateCodeAsync(userId, client, request.redirect_uri, request.code_challenge, NormalizeScopes(request.scope), isGranted);
        return Redirect(isGranted ? AddAuthorizationResponse(request.redirect_uri, code, request.state, null) : AddAuthorizationResponse(request.redirect_uri, null, request.state, "access_denied"));
    }

    /// <summary>Exchanges authorization codes or client credentials for an access token.</summary>
    [HttpPost("token")]
    [AllowAnonymous]
    [Consumes("application/x-www-form-urlencoded")]
    public async Task<IActionResult> Token([FromForm] TokenRequestForm? formModel)
    {
        try
        {
            _logger.LogInformation("OAuth token requested with grant_type: {GrantType}", formModel?.grant_type);
            if (formModel?.grant_type == "authorization_code")
            {
                if (string.IsNullOrWhiteSpace(formModel.code) || string.IsNullOrWhiteSpace(formModel.code_verifier) || string.IsNullOrWhiteSpace(formModel.client_id) || string.IsNullOrWhiteSpace(formModel.redirect_uri))
                    return BadRequest(new { error = "invalid_request", error_description = "Authorization-code parameters are required." });

                var grant = await _oauthClientService.RedeemAuthorizationCodeAsync(formModel.code, formModel.client_id, formModel.redirect_uri, formModel.code_verifier);
                if (grant == null) return BadRequest(new { error = "invalid_grant", error_description = "Authorization code is invalid, expired, redeemed, or does not match the PKCE verifier." });
                var user = await _userManager.FindByIdAsync(grant.UserId);
                if (user == null) return BadRequest(new { error = "invalid_grant", error_description = "Authorization-code user no longer exists." });
                var response = await GenerateJwtTokenAsync(user, grant.ClientId, grant.Scopes);
                if (await _oauthClientService.SupportsRefreshTokensAsync(grant.ClientId)) response.refresh_token = await _oauthClientService.CreateRefreshTokenAsync(user.Id, grant.ClientId, grant.Scopes);
                return Ok(response);
            }

            if (formModel?.grant_type == "refresh_token")
            {
                if (string.IsNullOrWhiteSpace(formModel.refresh_token) || string.IsNullOrWhiteSpace(formModel.client_id))
                    return BadRequest(new { error = "invalid_request", error_description = "Refresh-token parameters are required." });
                var grant = await _oauthClientService.RedeemRefreshTokenAsync(formModel.refresh_token, formModel.client_id);
                if (grant == null) return BadRequest(new { error = "invalid_grant", error_description = "Refresh token is invalid, expired, redeemed, or does not match the client." });
                var user = await _userManager.FindByIdAsync(grant.UserId);
                if (user == null) return BadRequest(new { error = "invalid_grant", error_description = "Refresh-token user no longer exists." });
                var response = await GenerateJwtTokenAsync(user, grant.ClientId, grant.Scopes);
                response.refresh_token = await _oauthClientService.CreateRefreshTokenAsync(user.Id, grant.ClientId, grant.Scopes);
                return Ok(response);
            }

            if (formModel?.grant_type == "client_credentials")
            {
                var serviceUserId = await _oauthClientService.ValidateClientCredentialsAsync(formModel.client_id, formModel.client_secret);
                if (string.IsNullOrEmpty(serviceUserId)) return BadRequest(new { error = "invalid_client", error_description = "Invalid client credentials." });
                var user = await _userManager.FindByIdAsync(serviceUserId);
                return user == null ? BadRequest(new { error = "invalid_client", error_description = "System user not found." }) : Ok(await GenerateJwtTokenAsync(user, formModel.client_id!, "mcp"));
            }

            return BadRequest(new { error = "unsupported_grant_type", error_description = $"Grant type '{formModel?.grant_type}' is not supported." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing OAuth token request");
            return StatusCode(500, new { error = "server_error", error_description = "An error occurred issuing token." });
        }
    }

    /// <summary>Returns details about the bearer-token user.</summary>
    [HttpGet("userinfo")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> UserInfo()
    {
        var userId = _userManager.GetUserId(User) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();
        return Ok(new { sub = user.Id, name = await GetDisplayNameAsync(user), email = user.Email, email_verified = user.EmailConfirmed, roles = await _userManager.GetRolesAsync(user) });
    }

    private async Task<OAuthClient?> ValidateAuthorizationRequestAsync(string? responseType, string? clientId, string? redirectUri, string? codeChallenge, string? codeChallengeMethod, string? scopes) =>
        string.Equals(responseType, "code", StringComparison.Ordinal) && string.Equals(codeChallengeMethod, "S256", StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(codeChallenge) ? await _oauthClientService.ValidateAuthorizationRequestAsync(clientId, redirectUri, scopes) : null;

    private async Task<TokenResponseModel> GenerateJwtTokenAsync(IdentityUser user, string clientId, string scopes)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]!));
        var roles = await _userManager.GetRolesAsync(user);
        var securityStamp = await _userManager.GetSecurityStampAsync(user);
        var displayName = await GetDisplayNameAsync(user);
        var expiryMinutes = double.TryParse(_configuration["Jwt:ExpiryMinutes"], out var value) ? value : 480;
        var tokenId = Guid.NewGuid().ToString();
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.Id), new(ClaimTypes.Name, displayName), new(UserDisplayName.ClaimType, displayName), new(ClaimTypes.Email, user.Email ?? string.Empty), new("azp", clientId), new("scope", scopes), new("sst", securityStamp), new(JwtRegisteredClaimNames.Jti, tokenId) };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var token = new JwtSecurityToken(_configuration["Jwt:Issuer"], _configuration["Jwt:Audience"], claims, expires: DateTime.Now.AddMinutes(expiryMinutes), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        _logger.LogInformation("JWT access token issued for client {ClientId}, user {UserId}, token ID {TokenId}, and scopes {Scopes}", clientId, user.Id, tokenId, scopes);
        return new TokenResponseModel { access_token = new JwtSecurityTokenHandler().WriteToken(token), expires_in = (int)(expiryMinutes * 60), user_id = user.Id, username = displayName, roles = roles };
    }

    private async Task<string> GetDisplayNameAsync(IdentityUser user) => (await _userManager.GetClaimsAsync(user)).FirstOrDefault(claim => claim.Type == UserDisplayName.ClaimType)?.Value ?? UserDisplayName.CreateDefault(user.UserName, user.Email);
    private string GetOrigin() => $"{Request.Scheme}://{Request.Host}";
    private static string NormalizeScopes(string? scopes) => string.Join(' ', (scopes ?? "mcp").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal));
    private static string AddAuthorizationResponse(string redirectUri, string? code, string? state, string? error) => QueryHelpers.AddQueryString(redirectUri, new Dictionary<string, string?> { ["code"] = code, ["state"] = state, ["error"] = error });
    private static object ToRegistrationResponse(OAuthClient client) => new { client_id = client.ClientId, client_name = client.ClientName, redirect_uris = client.RedirectUris.Split('\n', StringSplitOptions.RemoveEmptyEntries), token_endpoint_auth_method = client.TokenEndpointAuthMethod, grant_types = client.AllowedGrantTypes.Split(' ', StringSplitOptions.RemoveEmptyEntries), response_types = new[] { "code" }, scope = client.AllowedScopes };
}
