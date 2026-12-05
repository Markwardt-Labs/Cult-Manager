namespace Markwardt.CultManager;

/// <summary>
/// A room while it is being furnished.
/// </summary>
internal sealed record Nook
{
    /// <summary>Gets the kind of building.</summary>
    public required SiteKind Site { get; init; }

    /// <summary>Gets the floor it is on.</summary>
    public required FloorPlan Floor { get; init; }

    /// <summary>Gets which floor that is, from the ground up.</summary>
    public required int Level { get; init; }

    /// <summary>Gets the room.</summary>
    public required Room Room { get; init; }

    /// <summary>Gets the cells that are kept clear, as before a doorway.</summary>
    public required HashSet<Vector2I> Kept { get; init; }

    /// <summary>Gets the size along X.</summary>
    public int Width => Room.Area.Size.X;

    /// <summary>Gets the size along Y.</summary>
    public int Depth => Room.Area.Size.Y;
}
