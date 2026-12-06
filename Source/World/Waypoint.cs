namespace Markwardt.CultManager;

/// <summary>
/// What a destination on the world map is.
/// </summary>
internal enum WaypointKind
{
    /// <summary>The town the cult began in.</summary>
    Home,

    /// <summary>The city.</summary>
    City,

    /// <summary>A small place that can be claimed for what it yields.</summary>
    Outpost,

    /// <summary>The home town of a rival cult.</summary>
    RivalTown,
}

/// <summary>
/// The fixed facts of one destination.
/// </summary>
internal sealed record Waypoint
{
    /// <summary>Gets which destination it is.</summary>
    public required Destination Destination { get; init; }

    /// <summary>Gets what sort of place it is.</summary>
    public required WaypointKind Kind { get; init; }

    /// <summary>Gets the name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what it is, in a line.</summary>
    public required string Blurb { get; init; }

    /// <summary>Gets how many game hours the road takes from where the cult lives.</summary>
    public required int Hours { get; init; }

    /// <summary>Gets where it lies on the world map, as a share of the map's width and height.</summary>
    public required Vector2 Spot { get; init; }

    /// <summary>Gets the reputation level at which it first shows on the world map, so that the map grows with the climb. A rival's town also waits until its place is found out.</summary>
    public int Reveal { get; init; }

    /// <summary>Gets the rival cult whose home it is, or -1.</summary>
    public int Rival { get; init; } = -1;

    /// <summary>Gets the funds it costs to claim, for an outpost.</summary>
    public int Funds { get; init; }

    /// <summary>Gets the supplies it costs to claim, for an outpost.</summary>
    public int Supplies { get; init; }

    /// <summary>Gets what an outpost brings each day, in words.</summary>
    public string Yield { get; init; } = string.Empty;
}
