namespace Markwardt.CultManager;

/// <summary>
/// A room as drawn on a layout, before it is finished and furnished.
/// </summary>
internal sealed record RoomDraft
{
    /// <summary>Gets the cells it takes up.</summary>
    public required Rect2I Area { get; init; }

    /// <summary>Gets what it is for.</summary>
    public required RoomUse Use { get; init; }

    /// <summary>Gets the room on the same floor it opens off, or -1 for the one the others open off.</summary>
    public int Via { get; init; }

    /// <summary>Gets whether it is open along the whole of the wall it shares with that room.</summary>
    public bool Open { get; init; }

    /// <summary>Gets how many single beds it has for people who live in it.</summary>
    public int Beds { get; init; }

    /// <summary>Gets how many double beds it has for people who live in it.</summary>
    public int Doubles { get; init; }

    /// <summary>Gets which lodging of several rooms on its floor it is part of, or zero for none.</summary>
    public int Suite { get; init; }

    /// <summary>Gets what picks how a room of somebody's home is done up and furnished, or zero for any other.</summary>
    public int Decor { get; init; }
}
