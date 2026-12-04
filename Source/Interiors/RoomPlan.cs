namespace Markwardt.CultManager;

/// <summary>
/// The inside of one building: a floor of cells with its two back walls along the zero column and row, and
/// the door in the front edge at the highest row.
/// </summary>
internal sealed record RoomPlan
{
    /// <summary>Gets the size along X.</summary>
    public required int Width { get; init; }

    /// <summary>Gets the size along Y.</summary>
    public required int Depth { get; init; }

    /// <summary>Gets the column of the door.</summary>
    public required int Door { get; init; }

    /// <summary>Gets the floor.</summary>
    public required FloorStyle Floor { get; init; }

    /// <summary>Gets the walls.</summary>
    public required WallStyle Walls { get; init; }

    /// <summary>Gets the furniture.</summary>
    public List<Furnishing> Furnishings { get; } = [];

    /// <summary>Gets the places people take.</summary>
    public List<Spot> Spots { get; } = [];

    /// <summary>Gets or sets the corner of the four by four ritual circle, or null where there is none.</summary>
    public Vector2I? Circle { get; set; }

    /// <summary>Gets the cell just inside the door.</summary>
    public Vector2I DoorCell => new(Door, Depth - 1);

    /// <summary>Gets the position just outside the door, where people come and go.</summary>
    public Vector2 Doorstep => new(Door + 0.5f, Depth + 0.25f);

    /// <summary>
    /// Tells whether a cell is floor with nothing standing on it.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Whether it can be walked over.</returns>
    public bool Free(Vector2I cell)
        => cell.X >= 0 && cell.Y >= 0 && cell.X < Width && cell.Y < Depth && !Furnishings.Any(piece => !piece.Kind.Flat && piece.Covers(cell));
}
