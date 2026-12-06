namespace Markwardt.CultManager;

/// <summary>
/// Every place on the world map.
/// </summary>
internal interface IAtlas
{
    /// <summary>
    /// Gets every destination.
    /// </summary>
    IReadOnlyList<Waypoint> All { get; }

    /// <summary>
    /// Gets the rival cults, in order.
    /// </summary>
    IReadOnlyList<RivalCult> Rivals { get; }

    /// <summary>
    /// Gets one destination.
    /// </summary>
    /// <param name="destination">Which.</param>
    /// <returns>Its facts.</returns>
    Waypoint Get(Destination destination);

    /// <summary>
    /// Gets the destination that is a rival cult's home.
    /// </summary>
    /// <param name="rival">The rival's number.</param>
    /// <returns>Its facts.</returns>
    Waypoint HomeOf(int rival);
}

/// <inheritdoc />
internal sealed class Atlas : IAtlas
{
    /// <inheritdoc />
    public IReadOnlyList<Waypoint> All { get; } =
    [
        new() { Destination = Destination.PineValley, Kind = WaypointKind.Home, Name = "Pine Valley", Blurb = "The town that is yours.", Hours = 6, Spot = new(0.22f, 0.62f) },
        new() { Destination = Destination.City, Kind = WaypointKind.City, Name = "The City", Blurb = "A million souls who have never heard of you.", Hours = 6, Spot = new(0.62f, 0.34f) },
        new() { Destination = Destination.HollowFarm, Reveal = 14, Kind = WaypointKind.Outpost, Name = "Hollow Farm", Blurb = "A farm in the next valley, empty since the harvest failed. The barns are dry and nobody asks who sleeps there.", Hours = 3, Spot = new(0.10f, 0.40f), Funds = 15000, Supplies = 10, Yield = "supplies" },
        new() { Destination = Destination.BlackwaterLake, Reveal = 18, Kind = WaypointKind.Outpost, Name = "Blackwater Lake", Blurb = "A lake whose surface is never still. Fishermen will not camp on the east shore.", Hours = 4, Spot = new(0.50f, 0.82f), Funds = 90000, Supplies = 20, Yield = "essence" },
        new() { Destination = Destination.OldQuarry, Reveal = 15, Kind = WaypointKind.Outpost, Name = "Old Quarry", Blurb = "A quarry the company walked away from, with a lock that has not held in years.", Hours = 3, Spot = new(0.34f, 0.18f), Funds = 40000, Supplies = 15, Yield = "funds" },
        new() { Destination = Destination.RidgeLookout, Reveal = 17, Kind = WaypointKind.Outpost, Name = "Ridge Lookout", Blurb = "A fire watchtower above the county road. From the top, a patrol car can be seen an hour before it arrives.", Hours = 2, Spot = new(0.08f, 0.80f), Funds = 30000, Supplies = 10, Yield = "less police attention" },
        new() { Destination = Destination.CrossroadsMarket, Reveal = 16, Kind = WaypointKind.Outpost, Name = "Crossroads Market", Blurb = "A weekly market where two county roads cross. Nobody there minds what is handed out with the change.", Hours = 3, Spot = new(0.56f, 0.60f), Funds = 60000, Supplies = 5, Yield = "pamphlets" },
        new() { Destination = Destination.Emberfall, Reveal = 18, Kind = WaypointKind.RivalTown, Name = "Emberfall", Blurb = "A mill town where the Ashen Choir sings every night.", Hours = 8, Spot = new(0.86f, 0.14f), Rival = 0 },
        new() { Destination = Destination.Saltmere, Reveal = 18, Kind = WaypointKind.RivalTown, Name = "Saltmere", Blurb = "A fishing port ruled by the Tide Brethren.", Hours = 9, Spot = new(0.90f, 0.62f), Rival = 1 },
        new() { Destination = Destination.Gildenhall, Reveal = 18, Kind = WaypointKind.RivalTown, Name = "Gildenhall", Blurb = "A spa town of old money, home of the Gilded Hand.", Hours = 10, Spot = new(0.64f, 0.90f), Rival = 2 },
    ];

    /// <inheritdoc />
    public IReadOnlyList<RivalCult> Rivals { get; } =
    [
        new() { Name = "The Ashen Choir", Hold = Hold.Ashen, Home = Destination.Emberfall, Blurb = "Singers who burn what they cannot keep. Their hymns carry over Mill Town and the Neon Mile." },
        new() { Name = "The Tide Brethren", Hold = Hold.Tide, Home = Destination.Saltmere, Blurb = "Fishermen and dockhands who baptise in the harbor. Harbor Row keeps its doors shut after dark." },
        new() { Name = "The Gilded Hand", Hold = Hold.Gilded, Home = Destination.Gildenhall, Blurb = "Old money with a secret handshake. Nobody on Hillcrest Heights has ever admitted to a meeting." },
    ];

    /// <inheritdoc />
    public Waypoint Get(Destination destination)
        => All.First(waypoint => waypoint.Destination == destination);

    /// <inheritdoc />
    public Waypoint HomeOf(int rival)
        => All.First(waypoint => waypoint.Rival == rival);
}
