namespace Markwardt.CultManager;

/// <summary>
/// The floor something drawn indoors stands on, which decides what is drawn over what.
/// </summary>
internal readonly record struct Footing
{
    /// <summary>Gets the floor covered, in cells: without width for a wall, and without size for somebody standing.</summary>
    public required Rect2 Ground { get; init; }

    /// <summary>Gets how far the picture reaches to either side beyond the floor it covers, in cells across the screen.</summary>
    public float Girth { get; init; }
}
