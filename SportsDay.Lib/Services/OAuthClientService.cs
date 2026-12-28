using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Identity;
using SportsDay.Lib.Data;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Lib.Services;

/// <summary>Provides database-backed OAuth registration, consent, and authorization-code operations.</summary>
public class OAuthClientService : IOAuthClientService
{
    private const string McpScope = "mcp";
    private const string AuthorizationCodeGrantType = "authorization_code";
    private const string RefreshTokenGrantType = "refresh_token";
    private readonly SportsDayDbContext _context;
    private readonly ILogger<OAuthClientService> _logger;
    private readonly PasswordHasher<OAuthClient> _passwordHasher = new();

    /// <summary>Initializes the service.</summary>
    public OAuthClientService(SportsDayDbContext context, ILogger<OAuthClientService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<OAuthClient?> ValidateAuthorizationRequestAsync(string? clientId, string? redirectUri, string? scopes)
    {
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(redirectUri))
        {
            return null;
        }

        try
        {
            var client = await _context.OAuthClients.AsNoTracking()
                .SingleOrDefaultAsync(item => item.ClientId == clientId && item.IsActive);
            var isValid = client != null && HasExactRedirectUri(client, redirectUri) && HasAllowedScopes(client, scopes) && HasGrantType(client, AuthorizationCodeGrantType);
            if (!isValid)
            {
                _logger.LogWarning("OAuth authorization request rejected for client {ClientId}. ClientFound: {ClientFound}; RedirectUriMatches: {RedirectUriMatches}; ScopesAllowed: {ScopesAllowed}; AuthorizationCodeAllowed: {AuthorizationCodeAllowed}",
                    clientId, client != null, client != null && HasExactRedirectUri(client, redirectUri), client != null && HasAllowedScopes(client, scopes), client != null && HasGrantType(client, AuthorizationCodeGrantType));
            }

            return isValid ? client : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating OAuth authorization request for client {ClientId}", clientId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<OAuthClient> RegisterPublicClientAsync(string? clientName, IEnumerable<string>? redirectUris, IEnumerable<string>? grantTypes, string? scopes)
    {
        var normalizedRedirectUris = NormalizeRedirectUris(redirectUris);
        var normalizedGrantTypes = NormalizeGrantTypes(grantTypes);
        if (normalizedRedirectUris.Count == 0 || !AreValidRedirectUris(normalizedRedirectUris) || !AreValidScopes(scopes) || !AreValidGrantTypes(normalizedGrantTypes) || clientName?.Trim().Length > 200)
        {
            throw new ArgumentException("The dynamic client registration request is invalid.");
        }

        try
        {
            var client = new OAuthClient
            {
                Id = Guid.NewGuid(),
                ClientId = $"sportsday-{Guid.NewGuid():N}",
                ClientName = string.IsNullOrWhiteSpace(clientName) ? null : clientName.Trim(),
                RedirectUris = string.Join('\n', normalizedRedirectUris),
                AllowedScopes = NormalizeScopes(scopes),
                AllowedGrantTypes = string.Join(' ', normalizedGrantTypes),
                TokenEndpointAuthMethod = "none",
                CreatedAt = DateTime.Now,
                CreatedBy = "dynamic-client-registration"
            };
            _context.OAuthClients.Add(client);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Registered dynamic OAuth client {ClientId}", client.ClientId);
            return client;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering dynamic OAuth client");
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<string?> RecordConsentAndCreateCodeAsync(string userId, OAuthClient client, string redirectUri, string codeChallenge, string scopes, bool isGranted)
    {
        try
        {
            var consent = new OAuthConsent
            {
                Id = Guid.NewGuid(), UserId = userId, ClientId = client.ClientId, Scopes = NormalizeScopes(scopes),
                IsGranted = isGranted, DecidedAt = DateTime.Now, CreatedAt = DateTime.Now, CreatedBy = userId
            };
            _context.OAuthConsents.Add(consent);

            if (!isGranted)
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("OAuth consent denied by user {UserId} for client {ClientId}", userId, client.ClientId);
                return null;
            }

            var code = Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
            _context.OAuthAuthorizationCodes.Add(new OAuthAuthorizationCode
            {
                Id = Guid.NewGuid(), CodeHash = Hash(code), UserId = userId, ClientId = client.ClientId,
                RedirectUri = redirectUri, CodeChallenge = codeChallenge, Scopes = NormalizeScopes(scopes),
                ExpiresAt = DateTime.Now.AddMinutes(5), CreatedAt = DateTime.Now, CreatedBy = userId
            });
            await _context.SaveChangesAsync();
            _logger.LogInformation("OAuth authorization code issued for client {ClientId} and user {UserId}", client.ClientId, userId);
            return code;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording OAuth consent for client {ClientId}", client.ClientId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<OAuthAuthorizationCode?> RedeemAuthorizationCodeAsync(string code, string clientId, string redirectUri, string codeVerifier)
    {
        try
        {
            var now = DateTime.Now;
            var codeHash = Hash(code);
            var grant = await _context.OAuthAuthorizationCodes.AsNoTracking().SingleOrDefaultAsync(item => item.CodeHash == codeHash);
            var isRedeemed = grant?.RedeemedAt != null;
            var isExpired = grant?.ExpiresAt <= now;
            var clientMatches = grant != null && string.Equals(grant.ClientId, clientId, StringComparison.Ordinal);
            var redirectUriMatches = grant != null && string.Equals(grant.RedirectUri, redirectUri, StringComparison.Ordinal);
            var pkceMatches = grant != null && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(grant.CodeChallenge), Encoding.ASCII.GetBytes(CreateCodeChallenge(codeVerifier)));
            if (grant == null || isRedeemed || isExpired || !clientMatches || !redirectUriMatches || !pkceMatches)
            {
                _logger.LogWarning("OAuth authorization-code redemption rejected for client {ClientId}. CodeFound: {CodeFound}; Redeemed: {IsRedeemed}; Expired: {IsExpired}; ClientMatches: {ClientMatches}; RedirectUriMatches: {RedirectUriMatches}; PkceMatches: {PkceMatches}",
                    clientId, grant != null, isRedeemed, isExpired, clientMatches, redirectUriMatches, pkceMatches);
                return null;
            }

            if (_context.Database.IsRelational())
            {
                var redeemed = await _context.OAuthAuthorizationCodes.Where(item => item.Id == grant.Id && item.RedeemedAt == null && item.ExpiresAt > now)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.RedeemedAt, now));
                if (redeemed != 1)
                {
                    _logger.LogWarning("OAuth authorization-code conditional redemption did not affect a row for client {ClientId}. GrantExpiresAt: {GrantExpiresAt}; ApplicationNow: {ApplicationNow}", clientId, grant.ExpiresAt, now);
                    return null;
                }
            }
            else
            {
                var redeemableGrant = await _context.OAuthAuthorizationCodes.SingleOrDefaultAsync(item =>
                    item.Id == grant.Id && item.RedeemedAt == null && item.ExpiresAt > now);
                if (redeemableGrant == null)
                {
                    _logger.LogWarning("OAuth authorization-code conditional redemption did not find a redeemable row for client {ClientId}. GrantExpiresAt: {GrantExpiresAt}; ApplicationNow: {ApplicationNow}", clientId, grant.ExpiresAt, now);
                    return null;
                }

                redeemableGrant.RedeemedAt = now;
                await _context.SaveChangesAsync();
            }

            _logger.LogInformation("OAuth authorization code redeemed for client {ClientId} and user {UserId}", clientId, grant.UserId);
            return grant;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error redeeming OAuth authorization code for client {ClientId}", clientId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<string?> ValidateClientCredentialsAsync(string? clientId, string? clientSecret)
    {
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
        {
            return null;
        }

        try
        {
            var client = await _context.OAuthClients.AsNoTracking().SingleOrDefaultAsync(item =>
                item.ClientId == clientId && item.IsActive && item.TokenEndpointAuthMethod == "client_secret_post");
            var isValid = client?.ClientSecretHash != null && client.ServiceUserId != null &&
                   _passwordHasher.VerifyHashedPassword(client, client.ClientSecretHash, clientSecret) != PasswordVerificationResult.Failed
                ? client.ServiceUserId : null;
            if (isValid == null)
            {
                _logger.LogWarning("OAuth client-credentials validation rejected for client {ClientId}", clientId);
            }

            return isValid;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating OAuth client credentials for client {ClientId}", clientId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> SupportsRefreshTokensAsync(string clientId)
    {
        try
        {
            var client = await _context.OAuthClients.AsNoTracking().SingleOrDefaultAsync(item => item.ClientId == clientId && item.IsActive);
            return client != null && HasGrantType(client, RefreshTokenGrantType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking refresh-token support for client {ClientId}", clientId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<string> CreateRefreshTokenAsync(string userId, string clientId, string scopes)
    {
        var token = Base64UrlEncode(RandomNumberGenerator.GetBytes(48));
        try
        {
            _context.OAuthRefreshTokens.Add(new OAuthRefreshToken
            {
                Id = Guid.NewGuid(), TokenHash = Hash(token), UserId = userId, ClientId = clientId, Scopes = NormalizeScopes(scopes),
                ExpiresAt = DateTime.Now.AddDays(30), CreatedAt = DateTime.Now, CreatedBy = userId
            });
            await _context.SaveChangesAsync();
            return token;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating refresh token for client {ClientId}", clientId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<OAuthRefreshToken?> RedeemRefreshTokenAsync(string refreshToken, string clientId)
    {
        try
        {
            var now = DateTime.Now;
            var token = await _context.OAuthRefreshTokens.AsNoTracking().SingleOrDefaultAsync(item => item.TokenHash == Hash(refreshToken));
            var isRedeemed = token?.RedeemedAt != null;
            var isExpired = token?.ExpiresAt <= now;
            var clientMatches = token != null && string.Equals(token.ClientId, clientId, StringComparison.Ordinal);
            if (token == null || isRedeemed || isExpired || !clientMatches)
            {
                _logger.LogWarning("OAuth refresh-token redemption rejected for client {ClientId}. TokenFound: {TokenFound}; Redeemed: {IsRedeemed}; Expired: {IsExpired}; ClientMatches: {ClientMatches}",
                    clientId, token != null, isRedeemed, isExpired, clientMatches);
                return null;
            }

            if (_context.Database.IsRelational())
            {
                var redeemed = await _context.OAuthRefreshTokens.Where(item => item.Id == token.Id && item.RedeemedAt == null && item.ExpiresAt > now)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.RedeemedAt, now));
                if (redeemed != 1)
                {
                    _logger.LogWarning("OAuth refresh-token conditional redemption did not affect a row for client {ClientId}. TokenExpiresAt: {TokenExpiresAt}; ApplicationNow: {ApplicationNow}", clientId, token.ExpiresAt, now);
                    return null;
                }
            }
            else
            {
                var redeemableToken = await _context.OAuthRefreshTokens.SingleOrDefaultAsync(item =>
                    item.Id == token.Id && item.RedeemedAt == null && item.ExpiresAt > now);
                if (redeemableToken == null)
                {
                    _logger.LogWarning("OAuth refresh-token conditional redemption did not find a redeemable row for client {ClientId}. TokenExpiresAt: {TokenExpiresAt}; ApplicationNow: {ApplicationNow}", clientId, token.ExpiresAt, now);
                    return null;
                }

                redeemableToken.RedeemedAt = now;
                await _context.SaveChangesAsync();
            }

            _logger.LogInformation("OAuth refresh token redeemed for client {ClientId} and user {UserId}", clientId, token.UserId);
            return token;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error redeeming refresh token for client {ClientId}", clientId);
            throw;
        }
    }

    private static bool HasExactRedirectUri(OAuthClient client, string redirectUri) =>
        client.RedirectUris.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains(redirectUri, StringComparer.Ordinal);

    private static bool HasAllowedScopes(OAuthClient client, string? scopes) =>
        NormalizeScopes(scopes).Split(' ').All(scope => client.AllowedScopes.Split(' ').Contains(scope, StringComparer.Ordinal));

    private static bool HasGrantType(OAuthClient client, string grantType) => client.AllowedGrantTypes.Split(' ').Contains(grantType, StringComparer.Ordinal);

    private static bool AreValidScopes(string? scopes) => NormalizeScopes(scopes) == McpScope;

    private static bool AreValidGrantTypes(IReadOnlyCollection<string> grantTypes) => grantTypes.Contains(AuthorizationCodeGrantType, StringComparer.Ordinal) && grantTypes.All(type => type is AuthorizationCodeGrantType or RefreshTokenGrantType);

    private static string NormalizeScopes(string? scopes) => string.Join(' ', (scopes ?? McpScope).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal));

    private static List<string> NormalizeRedirectUris(IEnumerable<string>? redirectUris) =>
        redirectUris?.Where(uri => !string.IsNullOrWhiteSpace(uri)).Select(uri => uri.Trim()).Distinct(StringComparer.Ordinal).ToList() ?? [];

    private static List<string> NormalizeGrantTypes(IEnumerable<string>? grantTypes) =>
        grantTypes?.Where(type => !string.IsNullOrWhiteSpace(type)).Select(type => type.Trim()).Distinct(StringComparer.Ordinal).ToList() ?? [AuthorizationCodeGrantType];

    private static bool AreValidRedirectUris(IEnumerable<string> redirectUris) => redirectUris.All(uri =>
        Uri.TryCreate(uri, UriKind.Absolute, out var parsed) && string.IsNullOrEmpty(parsed.Fragment) &&
        (parsed.Scheme == Uri.UriSchemeHttps || (parsed.Scheme == Uri.UriSchemeHttp && parsed.IsLoopback)));

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static string CreateCodeChallenge(string verifier) => Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    private static string Base64UrlEncode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
