namespace Markwardt.CultManager;

/// <summary>
/// One room of a floor.
/// </summary>
internal sealed record Room
{
    /// <summary>Gets the cells it takes up.</summary>
    public required Rect2I Area { get; init; }

    /// <summary>Gets what it is for.</summary>
    public required RoomUse Use { get; init; }

    /// <summary>Gets the floor.</summary>
    public required FloorStyle Floor { get; init; }

    /// <summary>Gets the walls.</summary>
    public required WallStyle Walls { get; init; }

    /// <summary>Gets whether only those who belong there use its places.</summary>
    public bool Private { get; init; }

    /// <summary>Gets how many single beds it has for people who live in it.</summary>
    public int Beds { get; init; }

    /// <summary>Gets how many double beds it has for people who live in it.</summary>
    public int Doubles { get; init; }

    /// <summary>Gets which lodging of several rooms on its floor it is part of, or zero for none.</summary>
    public int Suite { get; init; }

    /// <summary>Gets the middle of the room, in cells.</summary>
    public Vector2 Middle => Area.Position + ((Vector2)Area.Size / 2f);

    /// <summary>Gets what picks how a room of somebody's home is done up and furnished, or zero for any other.</summary>
    public int Decor { get; init; }
}
