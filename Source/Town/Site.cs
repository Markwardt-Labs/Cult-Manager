namespace Markwardt.CultManager;

/// <summary>
/// One place standing in the town.
/// </summary>
internal sealed record Site
{
    /// <summary>Gets the identifier, which is also the position in the town's list.</summary>
    public required int Id { get; init; }

    /// <summary>Gets the facts of its kind.</summary>
    public required SiteType Type { get; init; }

    /// <summary>Gets the footprint cell with the lowest column and row.</summary>
    public required GridCell Origin { get; init; }

    /// <summary>Gets which of its kind's pictures it wears.</summary>
    public int Look { get; init; }

    /// <summary>Gets the name shown to the player.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the kind.</summary>
    public SiteKind Kind => Type.Kind;

    /// <summary>Gets the middle of the footprint.</summary>
    public Vector2 Center => new(Origin.X + ((Type.Width - 1) / 2f), Origin.Y + ((Type.Depth - 1) / 2f));

    /// <summary>Gets the walkable cell where people arrive: before the door of a building, or near the front of open ground.</summary>
    public GridCell Entrance => Type.Outdoor ? Origin.Offset(Type.Door, Type.Depth - 2) : Origin.Offset(Type.Door, Type.Depth);

    /// <summary>
    /// Tells whether a cell lies within the footprint.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Whether it is inside.</returns>
    public bool Contains(GridCell cell)
        => cell.X >= Origin.X && cell.Y >= Origin.Y && cell.X < Origin.X + Type.Width && cell.Y < Origin.Y + Type.Depth;
}
