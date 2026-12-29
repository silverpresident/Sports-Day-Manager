using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.ViewModels;

namespace SportsDay.Lib.Services.Interfaces;

/// <summary>
/// Service interface for managing and retrieving event results.
/// Results represent participant placements and scores in events.
/// </summary>
public interface IResultService
{
    /// <summary>Gets results for a tournament with their display relationships.</summary>
    Task<IEnumerable<Result>> GetByTournamentIdAsync(Guid tournamentId);

    /// <summary>Gets a result with its display relationships.</summary>
    Task<Result?> GetByIdWithDetailsAsync(Guid resultId);

    /// <summary>Creates a scored result for an event participant.</summary>
    Task<Result> CreateResultAsync(Guid eventId, Guid participantId, int? placement, decimal? speedOrDistance,
        string? resultLabel, bool isPublished, string createdBy);

    /// <summary>Deletes a result by identifier.</summary>
    Task DeleteResultAsync(Guid resultId);

    /// <summary>Sets publication for all results in an event.</summary>
    Task SetEventResultsPublicationAsync(Guid eventId, bool isPublished, string updatedBy);
    /// <summary>
    /// Updates results entered for one event, ranking measured results before applying
    /// points to placement-only results.
    /// </summary>
    /// <param name="eventId">The event containing the results.</param>
    /// <param name="results">The entered result values.</param>
    /// <param name="updatedBy">The user making the update.</param>
    /// <returns>The updated results.</returns>
    Task<IReadOnlyCollection<Result>> UpdateEventResultsAsync(
        Guid eventId,
        IEnumerable<ResultUpdateRequest> results,
        string updatedBy);

    /// <summary>
    /// Updates a result and recalculates its points from the event point system.
    /// </summary>
    /// <param name="resultId">The result to update.</param>
    /// <param name="participantId">The participant associated with the result.</param>
    /// <param name="houseId">The participant's house.</param>
    /// <param name="placement">The placement, if applicable.</param>
    /// <param name="speedOrDistance">The measured speed or distance, if applicable.</param>
    /// <param name="resultLabel">An optional DQ, DNF, or DNS status.</param>
    /// <param name="isPublished">Whether the result is publicly visible.</param>
    /// <param name="updatedBy">The user making the update.</param>
    /// <returns>The updated result.</returns>
    Task<Result> UpdateResultAsync(
        Guid resultId,
        Guid participantId,
        int houseId,
        int? placement,
        decimal? speedOrDistance,
        string? resultLabel,
        bool isPublished,
        string updatedBy);

    /// <summary>
    /// Gets the complete results index view model with filtering options.
    /// </summary>
    /// <param name="division">Optional division filter.</param>
    /// <param name="eventClass">Optional event class filter.</param>
    /// <param name="category">Optional category filter.</param>
    /// <param name="houseId">Optional house filter.</param>
    /// <param name="eventId">Optional event filter.</param>
    /// <returns>The results index view model.</returns>
    Task<ResultsIndexViewModel> GetResultsIndexAsync(
        DivisionType? division = null,
        EventClass? eventClass = null,
        string? category = null,
        int? houseId = null,
        Guid? eventId = null);

    /// <summary>
    /// Gets all results for the active tournament.
    /// </summary>
    /// <returns>Collection of result view models.</returns>
    Task<IEnumerable<ResultViewModel>> GetAllResultsAsync();

    /// <summary>
    /// Gets results filtered by division.
    /// </summary>
    /// <param name="division">The division to filter by.</param>
    /// <returns>Collection of result view models.</returns>
    Task<IEnumerable<ResultViewModel>> GetResultsByDivisionAsync(DivisionType division);

    /// <summary>
    /// Gets results filtered by house.
    /// </summary>
    /// <param name="houseId">The house ID to filter by.</param>
    /// <returns>Collection of result view models.</returns>
    Task<IEnumerable<ResultViewModel>> GetResultsByHouseAsync(int houseId);

    /// <summary>
    /// Gets results filtered by event.
    /// </summary>
    /// <param name="eventId">The event ID to filter by.</param>
    /// <returns>Collection of result view models.</returns>
    Task<IEnumerable<ResultViewModel>> GetResultsByEventAsync(Guid eventId);

    /// <summary>
    /// Gets a specific result by ID.
    /// </summary>
    /// <param name="resultId">The result ID.</param>
    /// <returns>The result view model, or null if not found.</returns>
    Task<ResultViewModel?> GetResultByIdAsync(Guid resultId);

    /// <summary>
    /// Gets all categories configured by events in the active tournament.
    /// </summary>
    /// <returns>Collection of category names.</returns>
    Task<IEnumerable<string>> GetCategoriesWithResultsAsync();

    /// <summary>
    /// Gets all houses available for filtering.
    /// </summary>
    /// <returns>Collection of house ID and name pairs.</returns>
    Task<IEnumerable<(int Id, string Name)>> GetHousesWithResultsAsync();

    /// <summary>
    /// Gets all events in the active tournament.
    /// </summary>
    /// <returns>Collection of event ID and name pairs.</returns>
    Task<IEnumerable<(Guid Id, string Name)>> GetEventsWithResultsAsync();

    /// <summary>
    /// Gets the top results (podium finishers) for the active tournament.
    /// </summary>
    /// <param name="count">Number of top results to return.</param>
    /// <returns>Collection of result view models.</returns>
    Task<IEnumerable<ResultViewModel>> GetTopResultsAsync(int count = 10);

    /// <summary>
    /// Gets results summary statistics for the active tournament.
    /// </summary>
    /// <returns>Result statistics view model.</returns>
    Task<ResultStatisticsViewModel> GetResultStatisticsAsync();
}
