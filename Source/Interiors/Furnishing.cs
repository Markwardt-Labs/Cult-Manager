namespace Markwardt.CultManager;

/// <summary>
/// One piece of furniture standing in a room.
/// </summary>
internal sealed record Furnishing
{
    /// <summary>Gets what it is.</summary>
    public required FurnitureKind Kind { get; init; }

    /// <summary>Gets the covered cell with the lowest column and row.</summary>
    public required Vector2I Cell { get; init; }

    /// <summary>Gets whether it is mirrored, to face +X in place of +Y.</summary>
    public bool Turned { get; init; }

    /// <summary>Gets the cells covered, along X and Y.</summary>
    public Vector2I Size => Turned ? new(Kind.Size.Y, Kind.Size.X) : Kind.Size;

    /// <summary>Gets every cell covered.</summary>
    public IEnumerable<Vector2I> Cells => Enumerable.Range(0, Size.X * Size.Y).Select(index => Cell + new Vector2I(index % Size.X, index / Size.X));

    /// <summary>
    /// Tells whether it covers a cell.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Whether it does.</returns>
    public bool Covers(Vector2I cell)
        => cell.X >= Cell.X && cell.Y >= Cell.Y && cell.X < Cell.X + Size.X && cell.Y < Cell.Y + Size.Y;
}
