using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace SportsDay.Web.Controllers
{
    [ApiController]
    [Route("connect")]
    public class OAuthController : ControllerBase
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<OAuthController> _logger;

        public OAuthController(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            IConfiguration configuration,
            ILogger<OAuthController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _configuration = configuration;
            _logger = logger;
        }

        /// <summary>
        /// OAuth 2.0 Token Endpoint
        /// Supports grant_type=password and grant_type=client_credentials
        /// </summary>
        [HttpPost("token")]
        [Consumes("application/x-www-form-urlencoded", "application/json")]
        public async Task<IActionResult> Token([FromForm] TokenRequestForm? formModel)
        {
            try
            {
                string? grantType = formModel?.grant_type ?? Request.Form["grant_type"].FirstOrDefault();
                string? username = formModel?.username ?? Request.Form["username"].FirstOrDefault();
                string? password = formModel?.password ?? Request.Form["password"].FirstOrDefault();
                string? clientId = formModel?.client_id ?? Request.Form["client_id"].FirstOrDefault();
                string? clientSecret = formModel?.client_secret ?? Request.Form["client_secret"].FirstOrDefault();

                _logger.LogInformation("OAuth token requested with grant_type: {GrantType}", grantType);

                if (grantType == "password")
                {
                    if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                    {
                        return BadRequest(new { error = "invalid_request", error_description = "username and password are required" });
                    }

                    var user = await _userManager.FindByEmailAsync(username) ?? await _userManager.FindByNameAsync(username);
                    if (user == null)
                    {
                        return BadRequest(new { error = "invalid_grant", error_description = "Invalid credentials" });
                    }

                    var result = await _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
                    if (!result.Succeeded)
                    {
                        return BadRequest(new { error = "invalid_grant", error_description = "Invalid credentials" });
                    }

                    var tokenResponse = await GenerateJwtTokenAsync(user);
                    return Ok(tokenResponse);
                }
                else if (grantType == "client_credentials")
                {
                    var configuredClientId = _configuration["OAuth:ClientCredentials:ClientId"];
                    var configuredSecret = _configuration["OAuth:ClientCredentials:ClientSecret"];
                    var configuredUserId = _configuration["OAuth:ClientCredentials:UserId"];
                    if (string.IsNullOrWhiteSpace(configuredClientId) ||
                        string.IsNullOrWhiteSpace(configuredSecret) ||
                        !string.Equals(clientId, configuredClientId, StringComparison.Ordinal) ||
                        !string.Equals(clientSecret, configuredSecret, StringComparison.Ordinal))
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

                    var tokenResponse = await GenerateJwtTokenAsync(user);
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

            return Ok(new
            {
                sub = user.Id,
                name = user.UserName,
                email = user.Email,
                email_verified = user.EmailConfirmed,
                roles = roles
            });
        }

        private async Task<TokenResponseModel> GenerateJwtTokenAsync(IdentityUser user)
        {
            var jwtSecret = _configuration["Jwt:Secret"]
                ?? throw new InvalidOperationException("Jwt:Secret must be configured.");
            var jwtIssuer = _configuration["Jwt:Issuer"]
                ?? throw new InvalidOperationException("Jwt:Issuer must be configured.");
            var jwtAudience = _configuration["Jwt:Audience"]
                ?? throw new InvalidOperationException("Jwt:Audience must be configured.");
            var expiryMinutes = double.TryParse(_configuration["Jwt:ExpiryMinutes"], out var exp) ? exp : 480;

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var roles = await _userManager.GetRolesAsync(user);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.UserName ?? user.Email ?? string.Empty),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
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
                username = user.UserName ?? user.Email ?? string.Empty,
                roles = roles
            };
        }
    }

    public class TokenRequestForm
    {
        public string? grant_type { get; set; }
        public string? username { get; set; }
        public string? password { get; set; }
        public string? client_id { get; set; }
        public string? client_secret { get; set; }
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
