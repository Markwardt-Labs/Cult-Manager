namespace Markwardt.CultManager;

/// <summary>
/// How a kind of building is shared out into floors and rooms.
/// </summary>
internal sealed record BuildingLayout
{
    /// <summary>Gets the size along X.</summary>
    public required int Width { get; init; }

    /// <summary>Gets the size along Y.</summary>
    public required int Depth { get; init; }

    /// <summary>Gets the column of the door.</summary>
    public required int Door { get; init; }

    /// <summary>Gets the rooms of each floor, from the ground up.</summary>
    public required IReadOnlyList<IReadOnlyList<RoomDraft>> Floors { get; init; }

    /// <summary>Gets the back corner of the stairs, or null on one floor.</summary>
    public Vector2I? Stairs { get; init; }

    /// <summary>Gets the lodging kept for the cult's prophet should this become the cult's home, or null.</summary>
    public RoomAddress? Reserved { get; init; }
}
