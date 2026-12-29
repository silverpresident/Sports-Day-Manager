using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Azure.SignalR;
using System.Text;
using SportsDay.Lib.Data;
using SportsDay.Lib.Extensions;
using SportsDay.Web.Hubs;
using SportsDay.Web.Filters;
using System.Threading.RateLimiting;
using ModelContextProtocol.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<SportsDayDbContext>(options =>
    options.UseSqlServer(connectionString).ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));



builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<SportsDayDbContext>();

builder.Services.AddControllersWithViews();

// Add Swagger / OpenAPI API documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo
    {
        Title = "SportsDay Management API & OAuth Endpoint",
        Version = "v1",
        Description = "APIs for SportsDay management and OAuth 2.0 Token issuance"
    });
});

// Add SignalR
builder.Services.AddSignalR();
/*.AddAzureSignalR(options =>
{
    options.ConnectionString = builder.Configuration["Azure:SignalR:ConnectionString"];
    options.ServerStickyMode = ServerStickyMode.Required;
});
*/

// Add memory caching for dashboard and other services
builder.Services.AddMemoryCache();
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var path = context.Request.Path;
        var isSensitivePath = path.StartsWithSegments("/connect") ||
                              path.StartsWithSegments("/mcp") ||
                              path.StartsWithSegments("/Account/Login");
        var key = isSensitivePath ? $"{path}:{context.Connection.RemoteIpAddress}" : "general";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = isSensitivePath ? 30 : 1_000,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });
    options.OnRejected = (context, _) =>
    {
        context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger("RateLimiting")
            .LogWarning("Rate limit exceeded for {Path} from {RemoteIpAddress}", context.HttpContext.Request.Path, context.HttpContext.Connection.RemoteIpAddress);
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        return ValueTask.CompletedTask;
    };
});

// Add HttpContextAccessor and MCP User Context
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<SportsDay.Web.Services.IAnnouncementMarkdownRenderer, SportsDay.Web.Services.AnnouncementMarkdownRenderer>();
builder.Services.AddScoped<SportsDay.Web.McpTools.McpUserContext>();
builder.Services.AddScoped<SportsDay.Web.McpTools.McpAuthorizationService>();

// Add custom services
builder.Services.AddSportsDayServices();
builder.Services.AddSingleton<SportsDay.Lib.Services.Interfaces.IPointStandingsUpdateNotifier,
    SportsDay.Web.Services.SportsHubPointStandingsUpdateNotifier>();

// Add McpServer & Tools
builder.Services.AddMcpServer()
    .WithHttpTransport(options =>
    {
        // Keep Streamable HTTP compatible with clients that perform the
        // initialize handshake and open a server-to-client event stream.
        options.SessionMode = HttpServerSessionMode.StatefulForInitializeClients;
    })
    .WithTools<SportsDay.Web.McpTools.TournamentMcpTools>()
    .WithTools<SportsDay.Web.McpTools.EventMcpTools>()
    .WithTools<SportsDay.Web.McpTools.ParticipantMcpTools>()
    .WithTools<SportsDay.Web.McpTools.ResultMcpTools>()
    .WithTools<SportsDay.Web.McpTools.HouseMcpTools>()
    .WithTools<SportsDay.Web.McpTools.RecordMcpTools>()
    .WithTools<SportsDay.Web.McpTools.EventTemplateMcpTools>()
    .WithTools<SportsDay.Web.McpTools.DashboardMcpTools>()
    .WithTools<SportsDay.Web.McpTools.HouseLeaderMcpTools>()
    .WithTools<SportsDay.Web.McpTools.UserMcpTools>()
    .WithTools<SportsDay.Web.McpTools.EventClassGroupMcpTools>()
    .WithTools<SportsDay.Web.McpTools.AnnouncementMcpTools>()
    .WithTools<SportsDay.Web.McpTools.HouseMessageMcpTools>()
    .WithTools<SportsDay.Web.McpTools.EventUpdateMcpTools>()
    .WithTools<SportsDay.Web.McpTools.StandingSummaryMcpTools>()
    .WithTools<SportsDay.Web.McpTools.PointStandingsMcpTools>()
    .WithTools<SportsDay.Web.McpTools.McpSystemMcpTools>()
    .WithTools<SportsDay.Web.McpTools.TournamentCloneMcpTools>()
    .WithPrompts<SportsDay.Web.McpTools.PointStandingsAnnouncementMcpPrompts>()
    .WithResources<SportsDay.Web.McpTools.McpDocumentationResource>();

// Register filters
builder.Services.AddScoped<HouseLeaderHouseFilter>();

// Configure Identity options
builder.Services.Configure<IdentityOptions>(options =>
{
    // Password settings
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequiredLength = 5;
    options.Password.RequiredUniqueChars = 1;

    // Lockout settings
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // User settings
    options.User.AllowedUserNameCharacters =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
    options.User.RequireUniqueEmail = true;
});

// Configure cookie settings
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/mcp") ||
            context.Request.Path.StartsWithSegments("/SportsHub/admin"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// Configure JWT authentication and OAuth
var jwtSecret = builder.Configuration["Jwt:SecretKey"]
    ?? throw new InvalidOperationException("Jwt:SecretKey must be configured.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("Jwt:Issuer must be configured.");
var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("Jwt:Audience must be configured.");

if (jwtSecret.Length < 32)
{
    throw new InvalidOperationException("Jwt:Secret must contain at least 32 characters.");
}

var authenticationBuilder = builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
        options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
    })
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("JWT");
                var principal = context.Principal;
                if (principal == null)
                {
                    logger.LogWarning("JWT rejected because it does not contain a principal.");
                    context.Fail("Token principal is missing.");
                    return;
                }

                logger.LogInformation("JWT token validated for user: {UserName}", principal.Identity?.Name);
                var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<IdentityUser>>();
                var user = await userManager.GetUserAsync(principal);
                var tokenSecurityStamp = principal.FindFirst("sst")?.Value;
                if (user == null || string.IsNullOrEmpty(tokenSecurityStamp) ||
                    !string.Equals(tokenSecurityStamp, await userManager.GetSecurityStampAsync(user), StringComparison.Ordinal))
                {
                    logger.LogWarning("JWT rejected because the user no longer exists or its security stamp has changed.");
                    context.Fail("Token has been revoked.");
                }
            },
            OnChallenge = context =>
            {

                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("JWT");

                logger.LogWarning("JWT authentication challenge triggered. Error: {Error}, Description: {Description}",
                    context.Error, context.ErrorDescription);

                context.HandleResponse();
                context.Response.StatusCode = 401;
                var metadata = $"{context.Request.Scheme}://{context.Request.Host}/.well-known/oauth-protected-resource";
                context.Response.Headers.WWWAuthenticate = $"Bearer resource_metadata=\"{metadata}\", scope=\"mcp\"";
                return Task.CompletedTask;
            },
            OnAuthenticationFailed = (context) =>
            {
                var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("JWT");

                logger.LogError(context.Exception, "JWT authentication failed");

                // Optional: return extra info in development
                /*
                TODO: get this Environment from services?? 
                if (builder.Environment.IsDevelopment())
                {
                    context.Response.StatusCode = 401;
                    context.Response.ContentType = "application/json";
                    return context.Response.WriteAsync(new
                    {
                        error = "Authentication failed",
                        details = context.Exception.Message
                    }.ToString()!);
                }*/

                context.Response.StatusCode = 401;
                return Task.CompletedTask;
            }
        };

    });

var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authenticationBuilder.AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
    });
}

var microsoftClientId = builder.Configuration["Authentication:Microsoft:ClientId"];
var microsoftClientSecret = builder.Configuration["Authentication:Microsoft:ClientSecret"];
if (!string.IsNullOrWhiteSpace(microsoftClientId) && !string.IsNullOrWhiteSpace(microsoftClientSecret))
{
    authenticationBuilder.AddMicrosoftAccount(options =>
    {
        options.ClientId = microsoftClientId;
        options.ClientSecret = microsoftClientSecret;
    });
}

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpAccess", policy =>
    {
        policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme, IdentityConstants.ApplicationScheme);
        policy.RequireAuthenticatedUser();
        policy.RequireRole("Administrator", "Judge", "Scorekeeper", "HouseLeader");
        policy.RequireAssertion(context =>
            context.User.Identities.Any(identity => identity.AuthenticationType == IdentityConstants.ApplicationScheme) ||
            context.User.FindAll("scope").Any(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("mcp", StringComparer.Ordinal)));
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error/500");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
    context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
    context.Response.Headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.TryAdd("Permissions-Policy", "camera=(), geolocation=(), microphone=()");
    /*
    the CSP block the form redirect used by login, font loading
    context.Response.Headers.TryAdd(
        "Content-Security-Policy",
        "default-src 'self'; base-uri 'self'; object-src 'none'; frame-ancestors 'none'; form-action 'self'; img-src 'self' data: https:; style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net; script-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com; connect-src 'self' https: wss:");
    */
    await next();
});
app.UseStaticFiles();

app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/connect") &&
               !context.Request.Path.StartsWithSegments("/mcp") &&
               !context.Request.Path.StartsWithSegments("/swagger") &&
               !context.Request.Path.StartsWithSegments("/SportsHub"),
    branch => branch.UseStatusCodePagesWithReExecute("/Error/{0}"));

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SportsDay API v1");
    c.RoutePrefix = "swagger";
});

app.UseRouting();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

// Map MCP Endpoint secured with JWT / Identity authentication
app.MapMcp("/mcp")
   .RequireAuthorization("McpAccess");

// Map SignalR hub
app.MapHub<SportsHub>("/SportsHub").AllowAnonymous();
app.MapHub<AdminSportsHub>("/SportsHub/admin").RequireAuthorization("McpAccess");

// Initialize the database
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await DbInitializer.Initialize(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while initializing the database.");
    }
}

app.Run();

public partial class Program
{
}
