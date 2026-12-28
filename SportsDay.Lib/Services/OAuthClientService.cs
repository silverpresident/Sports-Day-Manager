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
            return client != null && HasExactRedirectUri(client, redirectUri) && HasAllowedScopes(client, scopes)
                ? client
                : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating OAuth authorization request for client {ClientId}", clientId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<OAuthClient> RegisterPublicClientAsync(string? clientName, IEnumerable<string>? redirectUris, string? scopes)
    {
        var normalizedRedirectUris = NormalizeRedirectUris(redirectUris);
        if (normalizedRedirectUris.Count == 0 || !AreValidRedirectUris(normalizedRedirectUris) || !AreValidScopes(scopes) || clientName?.Trim().Length > 200)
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
            var codeHash = Hash(code);
            var grant = await _context.OAuthAuthorizationCodes.AsNoTracking().SingleOrDefaultAsync(item => item.CodeHash == codeHash);
            if (grant == null || grant.RedeemedAt != null || grant.ExpiresAt <= DateTime.Now ||
                !string.Equals(grant.ClientId, clientId, StringComparison.Ordinal) ||
                !string.Equals(grant.RedirectUri, redirectUri, StringComparison.Ordinal) ||
                !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(grant.CodeChallenge), Encoding.ASCII.GetBytes(CreateCodeChallenge(codeVerifier))))
            {
                return null;
            }

            var redeemed = await _context.OAuthAuthorizationCodes
                .Where(item => item.Id == grant.Id && item.RedeemedAt == null && item.ExpiresAt > DateTime.Now)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.RedeemedAt, DateTime.Now));
            return redeemed == 1 ? grant : null;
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
            return client?.ClientSecretHash != null && client.ServiceUserId != null &&
                   _passwordHasher.VerifyHashedPassword(client, client.ClientSecretHash, clientSecret) != PasswordVerificationResult.Failed
                ? client.ServiceUserId
                : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating OAuth client credentials for client {ClientId}", clientId);
            throw;
        }
    }

    private static bool HasExactRedirectUri(OAuthClient client, string redirectUri) =>
        client.RedirectUris.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains(redirectUri, StringComparer.Ordinal);

    private static bool HasAllowedScopes(OAuthClient client, string? scopes) =>
        NormalizeScopes(scopes).Split(' ').All(scope => client.AllowedScopes.Split(' ').Contains(scope, StringComparer.Ordinal));

    private static bool AreValidScopes(string? scopes) => NormalizeScopes(scopes) == McpScope;

    private static string NormalizeScopes(string? scopes) => string.Join(' ', (scopes ?? McpScope).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal));

    private static List<string> NormalizeRedirectUris(IEnumerable<string>? redirectUris) =>
        redirectUris?.Where(uri => !string.IsNullOrWhiteSpace(uri)).Select(uri => uri.Trim()).Distinct(StringComparer.Ordinal).ToList() ?? [];

    private static bool AreValidRedirectUris(IEnumerable<string> redirectUris) => redirectUris.All(uri =>
        Uri.TryCreate(uri, UriKind.Absolute, out var parsed) && string.IsNullOrEmpty(parsed.Fragment) &&
        (parsed.Scheme == Uri.UriSchemeHttps || (parsed.Scheme == Uri.UriSchemeHttp && parsed.IsLoopback)));

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static string CreateCodeChallenge(string verifier) => Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    private static string Base64UrlEncode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
