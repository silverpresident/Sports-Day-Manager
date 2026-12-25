using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Data;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Lib.Services;

/// <summary>
/// Resolves temporary test-login shortcuts while their configured expiry window is open.
/// </summary>
public class TestUserService : ITestUserService
{
    private const string AdministratorRole = "Administrator";
    private readonly SportsDayDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TestUserService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TestUserService"/> class.
    /// </summary>
    public TestUserService(
        SportsDayDbContext context,
        IConfiguration configuration,
        ILogger<TestUserService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IdentityUser?> GetAutomatedTestUserAsync(string email, string password)
    {
        if (!TryGetTestUserType(email, password, out var testUserType))
        {
            return null;
        }

        if (!IsAutomatedTestLoginEnabled())
        {
            _logger.LogWarning("Rejected {TestUserType} automated test login because its expiry is missing, invalid, or elapsed.", testUserType);
            return null;
        }

        try
        {
            var administratorRoleId = await GetAdministratorRoleIdAsync();
            return testUserType switch
            {
                TestUserType.Admin => await GetFirstAdministratorAsync(administratorRoleId),
                TestUserType.HouseLeader => await GetFirstHouseLeaderAsync(administratorRoleId),
                TestUserType.User => await GetFirstUnattachedUserAsync(administratorRoleId),
                _ => null
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resolving {TestUserType} automated test user", testUserType);
            throw;
        }
    }

    private async Task<string?> GetAdministratorRoleIdAsync() => await _context.Roles
        .AsNoTracking()
        .Where(role => role.Name == AdministratorRole)
        .Select(role => role.Id)
        .FirstOrDefaultAsync();

    private async Task<IdentityUser?> GetFirstAdministratorAsync(string? administratorRoleId)
    {
        if (administratorRoleId == null)
        {
            return null;
        }

        return await GetActiveUsers()
            .Where(user => _context.UserRoles.Any(userRole =>
                userRole.UserId == user.Id && userRole.RoleId == administratorRoleId))
            .FirstOrDefaultAsync();
    }

    private async Task<IdentityUser?> GetFirstHouseLeaderAsync(string? administratorRoleId)
    {
        var users = GetActiveUsers()
            .Where(user => _context.HouseLeaders.Any(houseLeader => houseLeader.UserId == user.Id));

        if (administratorRoleId != null)
        {
            users = users.Where(user => !_context.UserRoles.Any(userRole =>
                userRole.UserId == user.Id && userRole.RoleId == administratorRoleId));
        }

        return await users.FirstOrDefaultAsync();
    }

    private async Task<IdentityUser?> GetFirstUnattachedUserAsync(string? administratorRoleId)
    {
        var users = GetActiveUsers()
            .Where(user => !_context.HouseLeaders.Any(houseLeader => houseLeader.UserId == user.Id));

        if (administratorRoleId != null)
        {
            users = users.Where(user => !_context.UserRoles.Any(userRole =>
                userRole.UserId == user.Id && userRole.RoleId == administratorRoleId));
        }

        return await users.FirstOrDefaultAsync();
    }

    private IQueryable<IdentityUser> GetActiveUsers() => _context.Users
        .AsNoTracking()
        .Where(user => user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.Now)
        .OrderBy(user => user.UserName)
        .ThenBy(user => user.Id);

    private bool IsAutomatedTestLoginEnabled()
    {
        var configuredUntil = _configuration["Authentication:AllowAutomatedTestUserUntil"];
        return DateTime.TryParse(
                   configuredUntil,
                   CultureInfo.InvariantCulture,
                   DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeLocal,
                   out var allowedUntil) &&
               DateTime.Now <= allowedUntil;
    }

    private static bool TryGetTestUserType(string email, string password, out TestUserType testUserType)
    {
        if (email == "admin@local" && password == "Admin")
        {
            testUserType = TestUserType.Admin;
            return true;
        }

        if (email == "houseleader@local" && password == "HouseLeader")
        {
            testUserType = TestUserType.HouseLeader;
            return true;
        }

        if (email == "user@local" && password == "Password123")
        {
            testUserType = TestUserType.User;
            return true;
        }

        testUserType = default;
        return false;
    }

    private enum TestUserType
    {
        Admin,
        HouseLeader,
        User
    }
}
