using System.ComponentModel.DataAnnotations;

namespace SportsDay.Web.Models;

/// <summary>Contains a pending OAuth authorization request and the user's decision.</summary>
public class AuthorizationConsentViewModel
{
    [Required] public string response_type { get; set; } = string.Empty;
    [Required] public string client_id { get; set; } = string.Empty;
    [Required] public string redirect_uri { get; set; } = string.Empty;
    [Required] public string code_challenge { get; set; } = string.Empty;
    [Required] public string code_challenge_method { get; set; } = string.Empty;
    [Required] public string scope { get; set; } = "mcp";
    public string? state { get; set; }
    [Required] public string decision { get; set; } = string.Empty;
    public string ClientDisplayName { get; set; } = string.Empty;
}

/// <summary>Represents the RFC 7591 dynamic client-registration request body.</summary>
public class DynamicClientRegistrationRequest
{
    public string? client_name { get; set; }
    public string[]? redirect_uris { get; set; }
    public string? token_endpoint_auth_method { get; set; }
    public string[]? grant_types { get; set; }
    public string[]? response_types { get; set; }
    public string? scope { get; set; }
}

/// <summary>Represents an OAuth token request form.</summary>
public class TokenRequestForm
{
    public string? grant_type { get; set; }
    public string? client_id { get; set; }
    public string? client_secret { get; set; }
    public string? code { get; set; }
    public string? redirect_uri { get; set; }
    public string? code_verifier { get; set; }
    public string? refresh_token { get; set; }
}

/// <summary>Represents an OAuth access-token response.</summary>
public class TokenResponseModel
{
    public string access_token { get; set; } = string.Empty;
    public string token_type { get; set; } = "Bearer";
    public int expires_in { get; set; }
    public string user_id { get; set; } = string.Empty;
    public string username { get; set; } = string.Empty;
    public IList<string> roles { get; set; } = new List<string>();
    public string? refresh_token { get; set; }
}
