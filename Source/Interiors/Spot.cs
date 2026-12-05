namespace Markwardt.CultManager;

/// <summary>
/// A place in a room where somebody can be.
/// </summary>
internal sealed record Spot
{
    /// <summary>Gets the floor it is on.</summary>
    public int Floor { get; init; }

    /// <summary>Gets what is done there.</summary>
    public required SpotUse Use { get; init; }

    /// <summary>Gets where the feet are, in cells from the floor's back corner.</summary>
    public required Vector2 Position { get; init; }

    /// <summary>Gets the heading taken there.</summary>
    public Facing Facing { get; init; } = Facing.SouthWest;

    /// <summary>Gets what is done there by whoever uses it, or none where that depends on who they are.</summary>
    public Pose Pose { get; init; }

    /// <summary>Gets whether somebody sits there though it is not simply a seat, as at a desk.</summary>
    public bool Sits { get; init; }

    /// <summary>Gets whether it is a seat drawn up to a table.</summary>
    public bool AtTable { get; init; }

    /// <summary>Gets how many pixels above the floor somebody is there, as on a chair or a bed.</summary>
    public int Raise { get; init; }

    /// <summary>Gets whether it is a bedroll laid on the floor rather than a bed.</summary>
    public bool Rolled { get; init; }
}
