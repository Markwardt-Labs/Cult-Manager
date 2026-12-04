namespace Markwardt.CultManager;

/// <summary>
/// A car driving about town. Traffic is only seen: no rule depends on it.
/// </summary>
internal sealed class Car
{
    /// <summary>Gets or sets the row of the car sheet.</summary>
    public int Kind { get; set; }

    /// <summary>Gets or sets the street it drives on, an index into the planner's streets.</summary>
    public int Street { get; set; }

    /// <summary>Gets or sets +1 or -1 along the street.</summary>
    public int Direction { get; set; }

    /// <summary>Gets or sets its lane, counted from 0 beside the center line out to the curb.</summary>
    public int Lane { get; set; }

    /// <summary>Gets or sets how far along the street it is, in cells.</summary>
    public float Along { get; set; }

    /// <summary>Gets or sets its speed in cells a second.</summary>
    public float Speed { get; set; }

    /// <summary>Gets or sets the street it last turned from or passed, so one junction is not weighed twice.</summary>
    public int Junction { get; set; } = -1;
}
