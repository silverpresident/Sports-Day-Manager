namespace SportsDay.Lib.Services.Interfaces;

/// <summary>
/// Notifies clients after a background point-standings update completes.
/// </summary>
public interface IPointStandingsUpdateNotifier
{
    /// <summary>Sends a notification that point standings have changed.</summary>
    Task NotifyUpdatedAsync();
}
