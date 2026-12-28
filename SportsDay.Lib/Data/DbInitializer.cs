using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Data;
using SportsDay.Lib.Models;
using System;
using System.IO;
using System.Threading.Tasks;

namespace SportsDay.Lib.Data
{
    public static class DbInitializer
    {
        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            using (var scope = serviceProvider.CreateScope())
            {
                var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
                var sportsDayDbContext = scope.ServiceProvider.GetRequiredService<SportsDayDbContext>();
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<SportsDayDbContext>>();

                // Apply any pending migrations
                try
                {
                    //Do not use EnsureCreated. It bypasses Migrations.
                    //await sportsDayDbContext.Database.EnsureCreatedAsync();
                    if (sportsDayDbContext.Database.IsRelational())
                    {
                        logger.LogInformation("Migration requested");
                        await sportsDayDbContext.Database.MigrateAsync();
                        logger.LogInformation("Migration completed");
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "An error occurred while migrating the database.");
                }

                // Execute SQL script from setup.sql
                /* var sqlScriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SQL", "setup.sql");
                 var sqlScript = File.ReadAllText(sqlScriptPath);
                 context.Database.ExecuteSqlRaw(sqlScript);*/

                // Seed initial data if needed
                try
                {
                    logger.LogInformation("Seeding started");
                    // Seed EventClassGroups first
                    await SeedEventClassGroupsAsync(scope.ServiceProvider);

                    // Seed default admin user
                    await SeedDefaultRolesAsync(scope.ServiceProvider);
                    await SeedDefaultUsersAsync(scope.ServiceProvider);
                    await SeedConfiguredOAuthClientsAsync(scope.ServiceProvider);
                    logger.LogInformation("Seeding completed");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "An error occurred while seeding the database.");
                }
            }
        }

        private static async Task SeedEventClassGroupsAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<SportsDayDbContext>();
            var logger = serviceProvider.GetRequiredService<ILogger<SportsDayDbContext>>();

            // Check if EventClassGroups already exist
            if (await context.EventClassGroups.AnyAsync())
            {
                logger.LogInformation("EventClassGroups already seeded");
                return;
            }

            logger.LogInformation("Seeding EventClassGroups");

            var classGroups = new[]
            {
                new EventClassGroup
                {
                    ClassGroupNumber = 0,
                    Name = "Open",
                    MaxParticipantAge = 0,
                    Description = "Open class with no age limit",
                    CreatedAt = DateTime.Now,
                    CreatedBy = "System"
                },
                new EventClassGroup
                {
                    ClassGroupNumber = 1,
                    Name = "Class 1",
                    MaxParticipantAge = 19,
                    Description = "Class 1 - Participants aged 19 and under",
                    CreatedAt = DateTime.Now,
                    CreatedBy = "System"
                },
                new EventClassGroup
                {
                    ClassGroupNumber = 2,
                    Name = "Class 2",
                    MaxParticipantAge = 16,
                    Description = "Class 2 - Participants aged 16 and under",
                    CreatedAt = DateTime.Now,
                    CreatedBy = "System"
                },
                new EventClassGroup
                {
                    ClassGroupNumber = 3,
                    Name = "Class 3",
                    MaxParticipantAge = 14,
                    Description = "Class 3 - Participants aged 14 and under",
                    CreatedAt = DateTime.Now,
                    CreatedBy = "System"
                },
                new EventClassGroup
                {
                    ClassGroupNumber = 4,
                    Name = "Class 4",
                    MaxParticipantAge = 12,
                    Description = "Class 4 - Participants aged 12 and under",
                    CreatedAt = DateTime.Now,
                    CreatedBy = "System"
                }
            };

            await context.EventClassGroups.AddRangeAsync(classGroups);
            await context.SaveChangesAsync();

            logger.LogInformation("EventClassGroups seeded successfully");
        }

        private static async Task SeedDefaultRolesAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // Create default roles if they don't exist
            string[] roles = { "Administrator", "Judge", "Scorekeeper", "Announcer", "HouseLeader", "Viewer" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }
        }
        private static async Task SeedDefaultUsersAsync(IServiceProvider serviceProvider)
        {
            var config = serviceProvider.GetRequiredService<IConfiguration>();
            var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();

            var defaultUsers = config.GetSection("DefaultUsers").Get<DefaultUser[]>();
            if (defaultUsers == null) return;
            foreach (var defaultUser in defaultUsers)
            {
                if (string.IsNullOrEmpty(defaultUser.Email))
                {
                    continue;
                }
                // Create default user if it doesn't exist
                var user = await userManager.FindByEmailAsync(defaultUser.Email);
                if (user != null)
                {
                    await EnsureDisplayNameAsync(userManager, user);
                    if (defaultUser.Role == "Administrator")
                    {
                        if (!await userManager.IsInRoleAsync(user, defaultUser.Role))
                        {
                            await userManager.AddToRoleAsync(user, defaultUser.Role);
                        }
                    }
                    if (defaultUser.ResetPassword && !string.IsNullOrEmpty(defaultUser.Password))
                    {
                        var hasPassword = await userManager.HasPasswordAsync(user);
                        if (hasPassword == false)
                        {
                            await userManager.AddPasswordAsync(user, defaultUser.Password);
                        }
                        else
                        {
                            await userManager.RemovePasswordAsync(user);
                            await userManager.AddPasswordAsync(user, defaultUser.Password);
                        }
                    }
                    continue;
                }
                if (string.IsNullOrEmpty(defaultUser.Password))
                {
                    defaultUser.Password = "sdm-admin2025";
                }
                if (string.IsNullOrEmpty(defaultUser.UserName))
                {
                    var i = defaultUser.Email.IndexOf("@");
                    defaultUser.UserName = defaultUser.Email.Substring(0, i);
                }

                var basicUser = new IdentityUser { UserName = defaultUser.UserName, Email = defaultUser.Email, EmailConfirmed = true };
                var result = await userManager.CreateAsync(basicUser, defaultUser.Password);
                if (result.Succeeded == false)
                {
                    continue;
                }
                await EnsureDisplayNameAsync(userManager, basicUser);
                if (string.IsNullOrEmpty(defaultUser.Role))
                {
                    defaultUser.Role = "Viewer";
                }
                await userManager.AddToRoleAsync(basicUser, defaultUser.Role);
            }
        }

        private static async Task EnsureDisplayNameAsync(UserManager<IdentityUser> userManager, IdentityUser user)
        {
            var claims = await userManager.GetClaimsAsync(user);
            if (!claims.Any(claim => claim.Type == UserDisplayName.ClaimType))
            {
                await userManager.AddClaimAsync(user, new System.Security.Claims.Claim(
                    UserDisplayName.ClaimType,
                    UserDisplayName.CreateDefault(user.UserName, user.Email)));
            }
        }

        private static async Task SeedConfiguredOAuthClientsAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<SportsDayDbContext>();
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var authorizationClientId = configuration["OAuth:AuthorizationCode:ClientId"];
            var redirectUris = configuration.GetSection("OAuth:AuthorizationCode:RedirectUris").Get<string[]>() ?? [];

            if (!string.IsNullOrWhiteSpace(authorizationClientId) && redirectUris.Length > 0 &&
                !await context.OAuthClients.AnyAsync(client => client.ClientId == authorizationClientId))
            {
                context.OAuthClients.Add(new OAuthClient
                {
                    Id = Guid.NewGuid(), ClientId = authorizationClientId, ClientName = authorizationClientId,
                    RedirectUris = string.Join('\n', redirectUris), AllowedScopes = "mcp", AllowedGrantTypes = "authorization_code", TokenEndpointAuthMethod = "none",
                    CreatedAt = DateTime.Now, CreatedBy = "configuration"
                });
            }

            var serviceClientId = configuration["OAuth:ClientCredentials:ClientId"];
            var serviceClientSecret = configuration["OAuth:ClientCredentials:ClientSecret"];
            var serviceUserId = configuration["OAuth:ClientCredentials:UserId"];
            if (!string.IsNullOrWhiteSpace(serviceClientId) && !string.IsNullOrWhiteSpace(serviceClientSecret) &&
                !string.IsNullOrWhiteSpace(serviceUserId) && !await context.OAuthClients.AnyAsync(client => client.ClientId == serviceClientId))
            {
                context.OAuthClients.Add(new OAuthClient
                {
                    Id = Guid.NewGuid(), ClientId = serviceClientId, ClientName = serviceClientId,
                    RedirectUris = string.Empty, AllowedScopes = configuration["OAuth:ClientCredentials:Scopes"] ?? "mcp", AllowedGrantTypes = "client_credentials",
                    TokenEndpointAuthMethod = "client_secret_post", ClientSecretHash = HashSecret(serviceClientSecret), ServiceUserId = serviceUserId,
                    CreatedAt = DateTime.Now, CreatedBy = "configuration"
                });
            }

            if (context.ChangeTracker.HasChanges())
            {
                await context.SaveChangesAsync();
            }
        }

        private static string HashSecret(string secret) => new PasswordHasher<OAuthClient>().HashPassword(new OAuthClient(), secret);

    }

    internal class DefaultUser
    {
        public string? Email { get; set; }
        public string? UserName { get; set; }
        public string? Password { get; set; }
        public string? Role { get; set; }
        public bool ResetPassword { get; set; } = false;
    }
}
