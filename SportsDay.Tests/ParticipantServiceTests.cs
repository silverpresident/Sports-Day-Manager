using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SportsDay.Lib.Data;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Tests;

public class ParticipantServiceTests
{
    [Fact]
    public async Task CreateAsync_AssignsConsecutiveNumbersWithinEachTournament()
    {
        var options = new DbContextOptionsBuilder<SportsDayDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new SportsDayDbContext(options);
        var firstTournament = new Tournament { Id = Guid.NewGuid(), Name = "First", AgeDate = DateTime.Now, TournamentDate = DateTime.Now };
        var secondTournament = new Tournament { Id = Guid.NewGuid(), Name = "Second", AgeDate = DateTime.Now, TournamentDate = DateTime.Now };
        context.Tournaments.AddRange(firstTournament, secondTournament);
        await context.SaveChangesAsync();

        var classGroups = new Mock<IEventClassGroupService>();
        classGroups.Setup(service => service.CalculateAge(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(12);
        classGroups.Setup(service => service.GetClassGroupByAgeAsync(12))
            .ReturnsAsync(new EventClassGroup { ClassGroupNumber = 4, Name = "Class 4" });
        var service = new ParticipantService(context, classGroups.Object, NullLogger<ParticipantService>.Instance);

        var first = await service.CreateAsync(CreateParticipant(firstTournament.Id, 99));
        var second = await service.CreateAsync(CreateParticipant(firstTournament.Id, 42));
        var otherTournament = await service.CreateAsync(CreateParticipant(secondTournament.Id, 12));

        Assert.Equal(1, first.ParticipantNumber);
        Assert.Equal(2, second.ParticipantNumber);
        Assert.Equal(1, otherTournament.ParticipantNumber);
    }

    private static Participant CreateParticipant(Guid tournamentId, int submittedNumber) => new()
    {
        TournamentId = tournamentId,
        HouseId = 1,
        FirstName = "Ava",
        LastName = "Brown",
        DateOfBirth = new DateTime(2014, 1, 1),
        GenderGroup = DivisionType.Girls,
        ParticipantNumber = submittedNumber,
        CreatedBy = "test"
    };
}
