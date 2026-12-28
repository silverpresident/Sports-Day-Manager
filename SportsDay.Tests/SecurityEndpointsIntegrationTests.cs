using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SportsDay.Lib.Data;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Tests;

public class SecurityEndpointsIntegrationTests : IClassFixture<SecurityEndpointsIntegrationTests.TestApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly TestApplicationFactory _factory;

    public SecurityEndpointsIntegrationTests(TestApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [Fact]
    public async Task UserInfo_RejectsAnonymousRequest()
    {
        var response = await _client.GetAsync("/connect/userinfo");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Mcp_RejectsAnonymousGetWithOAuthChallengeInsteadOfMethodNotAllowed()
    {
        var response = await _client.GetAsync("/mcp");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("oauth-protected-resource", response.Headers.WwwAuthenticate.ToString());
    }

    [Fact]
    public async Task McpProtectedResourceMetadata_DescribesTheMcpEndpoint()
    {
        var response = await _client.GetAsync("/.well-known/oauth-protected-resource");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/mcp", content);
        Assert.Contains("authorization_servers", content);
    }

    [Fact]
    public async Task OAuthAuthorizationServerMetadata_AdvertisesPkceEndpoints()
    {
        var response = await _client.GetAsync("/.well-known/oauth-authorization-server");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/connect/authorize", content);
        Assert.Contains("/connect/token", content);
        Assert.Contains("S256", content);
        Assert.Contains("registration_endpoint", content);
    }

    [Fact]
    public async Task DynamicClientRegistration_PersistsClientNameAndShowsItOnConsentScreen()
    {
        var registration = await _client.PostAsync("/connect/register", new StringContent("""
            { "client_name": "LAP MCP Collection", "redirect_uris": [ "https://oauth.pstmn.io/v1/browser-callback" ], "grant_types": [ "authorization_code", "refresh_token" ], "response_types": [ "code" ], "token_endpoint_auth_method": "none", "scope": "mcp" }
            """, Encoding.UTF8, "application/json"));
        var registrationDocument = JsonDocument.Parse(await registration.Content.ReadAsStringAsync());
        var clientId = registrationDocument.RootElement.GetProperty("client_id").GetString();

        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(clientId));

        await SignInAsAdministratorAsync();
        const string verifier = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNO1234567890";
        var challenge = Convert.ToBase64String(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var consent = await _client.GetAsync($"/connect/authorize?response_type=code&client_id={Uri.EscapeDataString(clientId!)}&redirect_uri={Uri.EscapeDataString("https://oauth.pstmn.io/v1/browser-callback")}&code_challenge={Uri.EscapeDataString(challenge)}&code_challenge_method=S256&scope=mcp");
        var content = await consent.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, consent.StatusCode);
        Assert.Contains("LAP MCP Collection", content);
        Assert.Contains("__RequestVerificationToken", content);

        var antiForgeryToken = Regex.Match(content, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        var decision = await _client.PostAsync("/connect/authorize", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["response_type"] = "code", ["client_id"] = clientId, ["redirect_uri"] = "https://oauth.pstmn.io/v1/browser-callback",
            ["code_challenge"] = challenge, ["code_challenge_method"] = "S256",
            ["scope"] = "mcp", ["decision"] = "allow", ["__RequestVerificationToken"] = antiForgeryToken
        }));

        Assert.Equal(HttpStatusCode.Redirect, decision.StatusCode);
        Assert.Contains("code=", decision.Headers.Location?.Query);
        var code = QueryHelpers.ParseQuery(decision.Headers.Location!.Query)["code"].Single()!;
        var token = await _client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code", ["client_id"] = clientId, ["redirect_uri"] = "https://oauth.pstmn.io/v1/browser-callback",
            ["code"] = code, ["code_verifier"] = verifier
        }));
        var tokenDocument = JsonDocument.Parse(await token.Content.ReadAsStringAsync());
        var refreshToken = tokenDocument.RootElement.GetProperty("refresh_token").GetString();

        Assert.Equal(HttpStatusCode.OK, token.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(refreshToken));

        var refreshedToken = await _client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token", ["client_id"] = clientId, ["refresh_token"] = refreshToken!
        }));
        Assert.Equal(HttpStatusCode.OK, refreshedToken.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SportsDayDbContext>();
        Assert.Contains(context.OAuthClients, client => client.ClientId == clientId && client.ClientName == "LAP MCP Collection" && client.AllowedGrantTypes == "authorization_code refresh_token");
        Assert.Contains(context.OAuthConsents, consent => consent.ClientId == clientId && consent.IsGranted);
        Assert.Contains(context.OAuthAuthorizationCodes, code => code.ClientId == clientId && code.RedeemedAt != null);
        Assert.Contains(context.OAuthRefreshTokens, refresh => refresh.ClientId == clientId && refresh.RedeemedAt == null);
    }

    [Fact]
    public async Task FallbackPolicy_ProtectsLegacyHouseLeaderRoute()
    {
        var response = await _client.GetAsync("/XHouseLeader/Register");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task PublicSportsHub_AllowsAnonymousSubscriptionNegotiation()
    {
        var response = await _client.PostAsync("/SportsHub/negotiate?negotiateVersion=1", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AdminSportsHub_RejectsAnonymousPublishConnection()
    {
        var response = await _client.PostAsync("/SportsHub/admin/negotiate?negotiateVersion=1", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TokenEndpoint_RejectsRemovedPasswordGrant()
    {
        var response = await _client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["username"] = "user@example.com",
            ["password"] = "not-used"
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("unsupported_grant_type", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UnknownPublicUrl_ReturnsFriendlyNotFoundPage()
    {
        var response = await _client.GetAsync("/this-page-does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Page Not Found", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task LoginWithoutAntiforgeryToken_ReturnsFriendlyBadRequestPage()
    {
        var response = await _client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "user@example.com",
            ["Password"] = "invalid-password"
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Request Error", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PublicPage_IncludesSecurityHeaders()
    {
        var response = await _client.GetAsync("/Dashboard/Privacy");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
    }

    [Fact]
    public async Task DefaultIdentityRegistrationPage_IsNotMapped()
    {
        var response = await _client.GetAsync("/Identity/Account/Register");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_DoesNotRenderLegacyRefreshScripts()
    {
        var response = await _client.GetAsync("/");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/js/dashboard.js", content);
        Assert.DoesNotContain("/Home/Get", content);
        Assert.DoesNotContain("connection.on(", content);
    }

    [Theory]
    [InlineData("admin@local", "Admin", "/Admin")]
    [InlineData("houseleader@local", "HouseLeader", "/HouseLeader")]
    [InlineData("user@local", "Password123", "/")]
    public async Task TimeBoundedAutomatedTestLogin_SignsInSelectedUser(string userName, string password, string returnUrl)
    {
        await SeedAutomatedTestUsersAsync();

        var loginPage = await _client.GetStringAsync("/Account/Login");
        var token = Regex.Match(loginPage, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        Assert.NotEmpty(token);

        var response = await _client.PostAsync($"/Account/Login?returnUrl={returnUrl}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = userName,
            ["Password"] = password,
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(returnUrl, response.Headers.Location?.OriginalString);

        var authenticatedResponse = await _client.GetAsync(returnUrl);
        Assert.NotEqual(HttpStatusCode.Unauthorized, authenticatedResponse.StatusCode);
        Assert.DoesNotContain("/Account/Login", authenticatedResponse.Headers.Location?.OriginalString ?? string.Empty);
    }

    [Theory]
    [InlineData("admin@local", "Admin", "000-automated-admin")]
    [InlineData("houseleader@local", "HouseLeader", "000-automated-house-leader")]
    [InlineData("user@local", "Password123", "000-automated-user")]
    public async Task AutomatedTestUserService_SelectsExpectedUser(string email, string password, string expectedUserName)
    {
        await SeedAutomatedTestUsersAsync();

        using var scope = _factory.Services.CreateScope();
        var testUserService = scope.ServiceProvider.GetRequiredService<ITestUserService>();
        var user = await testUserService.GetAutomatedTestUserAsync(email, password);

        Assert.NotNull(user);
        Assert.Equal(expectedUserName, user.UserName);
    }

    private async Task SeedAutomatedTestUsersAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var context = scope.ServiceProvider.GetRequiredService<SportsDayDbContext>();

        foreach (var roleName in new[] { "Administrator", "HouseLeader" })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                Assert.True((await roleManager.CreateAsync(new IdentityRole(roleName))).Succeeded);
            }
        }

        var administrator = await userManager.FindByNameAsync("000-automated-admin");
        if (administrator == null)
        {
            administrator = new IdentityUser { UserName = "000-automated-admin", Email = "automated-admin@example.test", EmailConfirmed = true };
            Assert.True((await userManager.CreateAsync(administrator, "Automated1!")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(administrator, "Administrator")).Succeeded);
        }

        var houseLeader = await userManager.FindByNameAsync("000-automated-house-leader");
        if (houseLeader == null)
        {
            houseLeader = new IdentityUser { UserName = "000-automated-house-leader", Email = "automated-house-leader@example.test", EmailConfirmed = true };
            Assert.True((await userManager.CreateAsync(houseLeader, "Automated1!")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(houseLeader, "HouseLeader")).Succeeded);
        }

        if (!await context.HouseLeaders.AnyAsync(leader => leader.UserId == houseLeader.Id))
        {
            var house = new House { Name = "Automated Test House", Color = "#006400", ColorName = "Green", CreatedAt = DateTime.Now, CreatedBy = "test" };
            context.Houses.Add(house);
            await context.SaveChangesAsync();
            context.HouseLeaders.Add(new HouseLeader { HouseId = house.Id, UserId = houseLeader.Id, CreatedAt = DateTime.Now, CreatedBy = "test" });
            await context.SaveChangesAsync();
        }

        var standardUser = await userManager.FindByNameAsync("000-automated-user");
        if (standardUser == null)
        {
            standardUser = new IdentityUser { UserName = "000-automated-user", Email = "automated-user@example.test", EmailConfirmed = true };
            Assert.True((await userManager.CreateAsync(standardUser, "Automated1!")).Succeeded);
        }

        Assert.False(await userManager.IsInRoleAsync(standardUser, "Administrator"));
        Assert.False(await context.HouseLeaders.AnyAsync(leader => leader.UserId == standardUser.Id));
    }

    private async Task SignInAsAdministratorAsync()
    {
        await SeedAutomatedTestUsersAsync();
        var loginPage = await _client.GetStringAsync("/Account/Login");
        var token = Regex.Match(loginPage, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        Assert.NotEmpty(token);
        var response = await _client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "admin@local", ["Password"] = "Admin", ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    public sealed class TestApplicationFactory : WebApplicationFactory<Program>
    {
        public TestApplicationFactory()
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", "Server=(localdb)\\mssqllocaldb;Database=SportsDayTests;Trusted_Connection=True");
            Environment.SetEnvironmentVariable("Jwt__SecretKey", "test-signing-key-that-is-longer-than-thirty-two-characters");
            Environment.SetEnvironmentVariable("Jwt__Issuer", "SportsDayTests");
            Environment.SetEnvironmentVariable("Jwt__Audience", "SportsDayTests");
            Environment.SetEnvironmentVariable("Authentication__Google__ClientId", "test-google-client");
            Environment.SetEnvironmentVariable("Authentication__Google__ClientSecret", "test-google-secret");
            Environment.SetEnvironmentVariable("Authentication__Microsoft__ClientId", "test-microsoft-client");
            Environment.SetEnvironmentVariable("Authentication__Microsoft__ClientSecret", "test-microsoft-secret");
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=(localdb)\\mssqllocaldb;Database=SportsDayTests;Trusted_Connection=True",
                ["Jwt:SecretKey"] = "test-signing-key-that-is-longer-than-thirty-two-characters",
                ["Jwt:Issuer"] = "SportsDayTests",
                ["Jwt:Audience"] = "SportsDayTests",
                ["OAuth:AuthorizationCode:ClientId"] = "test-client",
                ["OAuth:AuthorizationCode:RedirectUris:0"] = "https://localhost/callback",
                ["Authentication:AllowAutomatedTestUserUntil"] = "2030-01-01T23:59:59"
            }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<SportsDayDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<SportsDayDbContext>>();
                services.AddDbContext<SportsDayDbContext>(options => options.UseInMemoryDatabase("SportsDaySecurityTests"));
            });
        }
    }
}
