namespace Markwardt.CultManager;

/// <summary>
/// A place in a room where somebody can be.
/// </summary>
internal sealed record Spot
{
    /// <summary>Gets what is done there.</summary>
    public required SpotUse Use { get; init; }

    /// <summary>Gets where the feet are, in cells from the room's back corner.</summary>
    public required Vector2 Position { get; init; }

    /// <summary>Gets the heading taken there.</summary>
    public Facing Facing { get; init; } = Facing.SouthWest;

    /// <summary>Gets how many pixels above the floor somebody is there, as on a chair or a bed.</summary>
    public int Raise { get; init; }
}
