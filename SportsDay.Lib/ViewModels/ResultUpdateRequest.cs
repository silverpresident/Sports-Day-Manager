namespace SportsDay.Lib.ViewModels;

/// <summary>
/// Represents an entered result value for an event.
/// </summary>
public class ResultUpdateRequest
{
    /// <summary>
    /// Gets or sets the result to update.
    /// </summary>
    public Guid ResultId { get; set; }

    /// <summary>
    /// Gets or sets the manually entered placement.
    /// </summary>
    public int? Placement { get; set; }

    /// <summary>
    /// Gets or sets the measured speed or distance.
    /// </summary>
    public decimal? SpeedOrDistance { get; set; }

    /// <summary>
    /// Gets or sets the optional DQ, DNF, or DNS label.
    /// </summary>
    public string? ResultLabel { get; set; }
}
