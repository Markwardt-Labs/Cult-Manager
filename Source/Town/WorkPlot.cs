namespace Markwardt.CultManager;

/// <summary>
/// A patch of open ground kept bare beside a place until the public work that goes on it is paid for.
/// </summary>
internal sealed record WorkPlot
{
    /// <summary>Gets the work that is built on the plot.</summary>
    public required PublicWork Work { get; init; }

    /// <summary>Gets the back corner of the plot.</summary>
    public required GridCell Origin { get; init; }

    /// <summary>Gets the size along X.</summary>
    public required int Width { get; init; }

    /// <summary>Gets the size along Y.</summary>
    public required int Depth { get; init; }

    /// <summary>Gets the plot as a rectangle.</summary>
    public GridRegion Region => new(Origin.X, Origin.Y, Width, Depth);
}
