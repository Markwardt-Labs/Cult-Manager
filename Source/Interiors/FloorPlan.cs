namespace Markwardt.CultManager;

/// <summary>
/// One storey of a building: a floor of cells shared out into rooms, with the building's two back walls along
/// the zero column and row. Low walls part the rooms except where there is a doorway.
/// </summary>
internal sealed record FloorPlan
{
    private readonly List<Furnishing> furnishings = [];
    private readonly HashSet<Vector2I> solid = [];
    private int[]? rooms;

    /// <summary>Gets the size along X.</summary>
    public required int Width { get; init; }

    /// <summary>Gets the size along Y.</summary>
    public required int Depth { get; init; }

    /// <summary>Gets the rooms, which together cover the whole floor.</summary>
    public required IReadOnlyList<Room> Rooms { get; init; }

    /// <summary>Gets the pairs of neighbouring cells with no wall between them though they belong to different rooms, the lower cell first.</summary>
    public HashSet<(Vector2I, Vector2I)> Doorways { get; } = [];

    /// <summary>Gets the doorways with a door hung in them, which are the single gaps in a wall and not a room open along a whole side; the lower cell first.</summary>
    public HashSet<(Vector2I, Vector2I)> Doors { get; } = [];

    /// <summary>Gets the furniture.</summary>
    public IReadOnlyList<Furnishing> Furnishings => furnishings;

    /// <summary>Gets the places people take.</summary>
    public List<Spot> Spots { get; } = [];

    /// <summary>Gets or sets the corner of the four by four ritual circle, or null where there is none.</summary>
    public Vector2I? Circle { get; set; }

    /// <summary>
    /// Puts a piece of furniture on the floor, which must not overlap one standing there already.
    /// </summary>
    /// <param name="piece">The piece.</param>
    public void Add(Furnishing piece)
    {
        furnishings.Add(piece);
        if (!piece.Kind.Flat)
        {
            solid.UnionWith(piece.Cells);
        }
    }

    /// <summary>
    /// Takes away the pieces put down last.
    /// </summary>
    /// <param name="count">How many.</param>
    public void TakeBack(int count)
    {
        foreach (Furnishing piece in furnishings.TakeLast(count).Where(piece => !piece.Kind.Flat))
        {
            solid.ExceptWith(piece.Cells);
        }

        furnishings.RemoveRange(furnishings.Count - count, count);
    }

    /// <summary>
    /// Tells whether a cell is on this floor.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Whether it is.</returns>
    public bool Has(Vector2I cell)
        => cell.X >= 0 && cell.Y >= 0 && cell.X < Width && cell.Y < Depth;

    /// <summary>
    /// Tells whether a cell is floor with nothing standing on it.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Whether it can be walked over.</returns>
    public bool Free(Vector2I cell)
        => Has(cell) && !solid.Contains(cell);

    /// <summary>
    /// Finds the room a cell belongs to.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The room's place in the list, or -1 off the floor.</returns>
    public int RoomAt(Vector2I cell)
        => Has(cell) ? (rooms ??= Index())[(cell.Y * Width) + cell.X] : -1;

    /// <summary>
    /// Finds the room a position lies in.
    /// </summary>
    /// <param name="position">The position, in cells.</param>
    /// <returns>The room's place in the list, or -1 off the floor.</returns>
    public int RoomAt(Vector2 position)
        => RoomAt(new Vector2I((int)position.X, (int)position.Y));

    /// <summary>
    /// Tells whether one can pass between two neighbouring cells, furniture aside.
    /// </summary>
    /// <param name="first">One cell.</param>
    /// <param name="second">The cell beside it.</param>
    /// <returns>Whether no wall stands between them.</returns>
    public bool Joined(Vector2I first, Vector2I second)
        => RoomAt(first) == RoomAt(second) || Doorways.Contains(first < second ? (first, second) : (second, first));

    private int[] Index()
        => [.. Enumerable.Range(0, Width * Depth).Select(index =>
            {
                Vector2I cell = new(index % Width, index / Width);
                for (int i = 0; i < Rooms.Count; i++)
                {
                    if (Rooms[i].Area.HasPoint(cell))
                    {
                        return i;
                    }
                }

                return -1;
            })];
}
