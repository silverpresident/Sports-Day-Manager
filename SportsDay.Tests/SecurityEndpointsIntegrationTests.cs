using System.Net;
using System.Net.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SportsDay.Lib.Data;

namespace SportsDay.Tests;

public class SecurityEndpointsIntegrationTests : IClassFixture<SecurityEndpointsIntegrationTests.TestApplicationFactory>
{
    private readonly HttpClient _client;

    public SecurityEndpointsIntegrationTests(TestApplicationFactory factory)
    {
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
        Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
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
                ["OAuth:AuthorizationCode:RedirectUris:0"] = "https://localhost/callback"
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
