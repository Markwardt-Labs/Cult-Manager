namespace Markwardt.CultManager;

/// <summary>
/// The inside of one building: floors the size of its lot, one above another, joined by stairs, with the door in
/// the front edge of the ground floor.
/// </summary>
internal sealed record BuildingPlan
{
    /// <summary>Gets the size along X.</summary>
    public required int Width { get; init; }

    /// <summary>Gets the size along Y.</summary>
    public required int Depth { get; init; }

    /// <summary>Gets the column of the door.</summary>
    public required int Door { get; init; }

    /// <summary>Gets the floors, from the ground up.</summary>
    public required IReadOnlyList<FloorPlan> Floors { get; init; }

    /// <summary>Gets the back corner of the stairs, the flight up with the flight down beside it, or null on one floor.</summary>
    public Vector2I? Stairs { get; init; }

    /// <summary>Gets the room the building is about: the cult's own where it is the cult's home, else the one behind the door.</summary>
    public required RoomAddress Heart { get; init; }

    /// <summary>Gets whether the heart is the cult's own room.</summary>
    public bool Seat { get; init; }

    /// <summary>Gets whose room is whose, by person.</summary>
    public Dictionary<int, RoomAddress> Lodgings { get; } = [];

    /// <summary>Gets the cell just inside the door.</summary>
    public Vector2I DoorCell => new(Door, Depth - 1);

    /// <summary>Gets the position just outside the door, where people come and go.</summary>
    public Vector2 Doorstep => new(Door + 0.5f, Depth + 0.25f);

    /// <summary>Gets where the stairs up are taken and the stairs down are left.</summary>
    public Vector2 FootOfStairs => (Stairs ?? Vector2I.Zero) + new Vector2(0.5f, 2.5f);

    /// <summary>Gets where the stairs down are taken and the stairs up are left.</summary>
    public Vector2 HeadOfStairs => (Stairs ?? Vector2I.Zero) + new Vector2(1.5f, 2.5f);

    /// <summary>
    /// Gets one room.
    /// </summary>
    /// <param name="address">Which.</param>
    /// <returns>The room.</returns>
    public Room At(RoomAddress address)
        => Floors[address.Floor].Rooms[address.Room];
}
