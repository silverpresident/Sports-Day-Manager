using Microsoft.Extensions.DependencyInjection;
using SportsDay.Lib.Services;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Lib.Workers;

namespace SportsDay.Lib.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSportsDayServices(this IServiceCollection services)
    {

        // Register all application services
        services.AddScoped<ITournamentService, TournamentService>();
        services.AddScoped<IHouseService, HouseService>();
        services.AddScoped<IHouseLeaderService, HouseLeaderService>();
        services.AddScoped<IHouseAuthorizationService, HouseAuthorizationService>();
        services.AddScoped<IHouseMessageService, HouseMessageService>();
        services.AddScoped<IParticipantService, ParticipantService>();
        services.AddScoped<IEventTemplateService, EventTemplateService>();
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IEventClassGroupService, EventClassGroupService>();
        services.AddScoped<IRecordService, RecordService>();
        services.AddScoped<IResultService, ResultService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IAnnouncementService, AnnouncementService>();
        services.AddScoped<IEventUpdateService, EventUpdateService>();
        services.AddScoped<IStandingSummaryService, StandingSummaryService>();
        services.AddScoped<IPointStandingsService, PointStandingsService>();
        services.AddScoped<IPointStandingsTriggerService, PointStandingsTriggerService>();
        services.AddSingleton<IPointStandingsUpdateNotifier, PointStandingsUpdateNotifier>();
        services.AddScoped<ITestUserService, TestUserService>();
        services.AddScoped<IOAuthClientService, OAuthClientService>();
        services.AddSingleton<IParticipantAgeRecalculationQueue, ParticipantAgeRecalculationQueue>();
        services.AddSingleton<IPointStandingsUpdateQueue, PointStandingsUpdateQueue>();
        services.AddHostedService<ParticipantAgeRecalculationWorker>();
        services.AddHostedService<PointStandingsUpdateWorker>();

#if DEBUG
        // Developer service only available in debug mode
        services.AddScoped<IDeveloperService, DeveloperService>();
#endif

        return services;
    }
}
