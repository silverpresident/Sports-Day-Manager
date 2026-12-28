using SportsDay.Lib.Models;

namespace SportsDay.Lib.Services.Interfaces;

/// <summary>Manages OAuth client registrations, consent decisions, and authorization codes.</summary>
public interface IOAuthClientService
{
    /// <summary>Validates an authorization request against a registered client.</summary>
    Task<OAuthClient?> ValidateAuthorizationRequestAsync(string? clientId, string? redirectUri, string? scopes);

    /// <summary>Registers a public PKCE OAuth client.</summary>
    Task<OAuthClient> RegisterPublicClientAsync(string? clientName, IEnumerable<string>? redirectUris, IEnumerable<string>? grantTypes, string? scopes);

    /// <summary>Records a consent decision and creates a short-lived code when consent is granted.</summary>
    Task<string?> RecordConsentAndCreateCodeAsync(string userId, OAuthClient client, string redirectUri, string codeChallenge, string scopes, bool isGranted);

    /// <summary>Redeems a single-use authorization code after validating the PKCE verifier.</summary>
    Task<OAuthAuthorizationCode?> RedeemAuthorizationCodeAsync(string code, string clientId, string redirectUri, string codeVerifier);

    /// <summary>Returns whether the client is registered for refresh tokens.</summary>
    Task<bool> SupportsRefreshTokensAsync(string clientId);

    /// <summary>Creates a refresh token for a client registered to receive one.</summary>
    Task<string> CreateRefreshTokenAsync(string userId, string clientId, string scopes);

    /// <summary>Redeems a refresh token once and returns its associated grant.</summary>
    Task<OAuthRefreshToken?> RedeemRefreshTokenAsync(string refreshToken, string clientId);

    /// <summary>Validates a confidential service client and returns its configured service user.</summary>
    Task<string?> ValidateClientCredentialsAsync(string? clientId, string? clientSecret);
}
