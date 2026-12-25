using SportsDay.Lib.Models;

namespace SportsDay.Tests;

public class UnitTest1
{
    [Fact]
    public void CreateDefault_UsesTheLocalPartOfAnEmailAddress()
    {
        var displayName = UserDisplayName.CreateDefault("staff.member@stjago.edu.jm", null);

        Assert.Equal("staff.member", displayName);
    }
}
