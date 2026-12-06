namespace Markwardt.CultManager;

/// <summary>
/// Every kind of place the town can hold.
/// </summary>
internal interface ISiteCatalog
{
    /// <summary>
    /// Gets all kinds of places.
    /// </summary>
    IReadOnlyList<SiteType> All { get; }

    /// <summary>
    /// Gets the city's own versions of the kinds of place that it builds up into towers.
    /// </summary>
    IReadOnlyList<SiteType> Metropolis { get; }

    /// <summary>
    /// Gets the facts of one kind.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Its facts.</returns>
    SiteType Get(SiteKind kind);

    /// <summary>
    /// Gets the facts of one kind as the city builds it: one large tower where the town has a small place, or the town's
    /// own kind where the city builds it no differently.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Its facts.</returns>
    SiteType Metropolitan(SiteKind kind);
}

/// <inheritdoc />
internal sealed class SiteCatalog : ISiteCatalog
{
    private readonly Dictionary<SiteKind, SiteType> byKind;
    private readonly Dictionary<SiteKind, SiteType> byMetropolitanKind;

    /// <summary>
    /// Initializes a new instance of the <see cref="SiteCatalog"/> class.
    /// </summary>
    public SiteCatalog()
    {
        All =
        [
            Home(SiteKind.House1, "House", 7, 6, 3, 4, 1) with { Looks = 4 },
            Home(SiteKind.House2, "House", 6, 6, 2, 6, 2) with { Looks = 4 },
            Home(SiteKind.House3, "Bungalow", 6, 5, 2, 4, 1) with { Looks = 4 },
            Home(SiteKind.House4, "Ranch House", 8, 6, 4, 6, 1) with { Looks = 4 },
            Home(SiteKind.Tent, "Tent", 3, 3, 1, 1) with { Looks = 4, Blurb = "Canvas, cardboard and somebody who has nowhere else." },
            Home(SiteKind.Trailer, "Trailer", 6, 4, 2, 2, 1) with { Looks = 4, Blurb = "A home on blocks. The rent is still late." },
            Home(SiteKind.Mansion, "Manor", 12, 9, 5, 8, 4) with { Looks = 3, Blurb = "Old money behind trimmed hedges." },
            Home(SiteKind.Apartments, "Maple Court Apartments", 12, 8, 5, 38, 11) with { Looks = 2 },
            Home(SiteKind.Motel, "Sleepy Pines Motel", 16, 6, 2, 8) with { Public = true, Protection = 4000, Income = 13000, Price = 1500 },
            Shop(SiteKind.Diner, "Dot's Diner", 10, 7, 4, 6, 22, "Coffee, pie and gossip.") with { Protection = 4500, Income = 15000, Price = 1400 },
            Shop(SiteKind.Supermarket, "ValuMart", 16, 12, 7, 7, 22, "The big grocery everybody passes through.") with { Income = 25000 },
            Shop(SiteKind.GasStation, "Starway Gas", 10, 8, 2, 0, 24, "Fuel, snacks and bored attendants.") with { Protection = 4000, Income = 12000, Price = 1200 },
            Shop(SiteKind.Bar, "The Rusty Nail", 8, 7, 3, 12, 2, "Where lonely men go to be heard.") with { Protection = 5000, Income = 17000, Price = 1600 },
            Shop(SiteKind.Laundromat, "Suds Laundromat", 8, 7, 3, 7, 23, "A fine place to wash money.") with { Protection = 3000, Income = 10000, Price = 700 },
            Shop(SiteKind.PawnShop, "Gold Star Pawn", 7, 7, 3, 9, 19, "Asks no questions about where things came from.") with { Protection = 4000, Income = 14000, Price = 1300 },
            Shop(SiteKind.Hardware, "Miller Hardware", 10, 8, 4, 8, 18, "Rope, shovels and candles.") with { Protection = 3500, Income = 11000, Price = 1100 },
            Shop(SiteKind.Convenience, "Quick Stop", 8, 7, 3, 0, 24, "Open all night.") with { Protection = 3500, Income = 10500, Price = 900 },
            Shop(SiteKind.Bank, "First Harvest Bank", 10, 9, 4, 9, 16, "Where the town keeps its money.") with { Income = 20000 },
            Shop(SiteKind.PrintShop, "Inkwell Print and Copy", 8, 7, 3, 8, 19, "Prints anything for cash.") with { Protection = 3000, Income = 9000, Price = 900 },
            Shop(SiteKind.AutoShop, "Lou's Auto", 12, 8, 2, 8, 18, "Grease, tools and spare parts.") with { Protection = 4000, Income = 13000, Price = 1300 },
            Shop(SiteKind.Nightclub, "Club Neon", 10, 9, 4, 19, 3, "Loud, dark and full of the searching.") with { Protection = 6000, Income = 22000, Price = 2400 },
            Shop(SiteKind.Cafe, "Morning Glory Cafe", 8, 7, 3, 6, 20, "Hot cups and regulars who talk.") with { Protection = 3000, Income = 9500, Price = 800 },
            Shop(SiteKind.BurgerBar, "Burger Barn", 9, 7, 4, 0, 24, "Fries at any hour of the night.") with { Protection = 4000, Income = 14000, Price = 1300 },
            Shop(SiteKind.Cinema, "Starlite Cinema", 12, 9, 5, 11, 2, "A flickering screen and a smell of butter.") with { Protection = 4500, Income = 16000, Price = 1900 },
            Shop(SiteKind.Gym, "Iron Works Gym", 10, 8, 4, 5, 23, "People trying to become somebody else.") with { Protection = 3500, Income = 12000, Price = 1100 },
            Civic(SiteKind.TownHall, "Town Hall", 14, 10, 6, 9, 17, "The mayor and council sit here."),
            Civic(SiteKind.PoliceStation, "Police Department", 12, 10, 5, 0, 24, "The only law for miles."),
            Civic(SiteKind.FireStation, "Fire Station", 12, 9, 2, 0, 24, "Volunteers and one red engine."),
            Civic(SiteKind.Church, "Grace Chapel", 9, 13, 4, 7, 21, "The competition.") with { Income = 6000 },
            Civic(SiteKind.School, "Valley Community College", 18, 10, 8, 8, 16, "Night classes, day classes and restless students."),
            Civic(SiteKind.Library, "Carnegie Library", 11, 9, 5, 9, 19, "Rumor says the basement holds old books.") with { Income = 3000 },
            Civic(SiteKind.Clinic, "Pine Valley Clinic", 11, 8, 5, 8, 20, "The town doctor's practice.") with { Income = 8000 },
            Civic(SiteKind.PostOffice, "Post Office", 9, 7, 4, 8, 17, "Everybody's mail passes through.") with { Income = 4000 },
            Shop(SiteKind.RadioStation, "WPNV 88.1 Radio", 10, 8, 4, 6, 24, "The only voice on the air.") with { Income = 15000, Price = 3000 },
            Shop(SiteKind.Newspaper, "The Valley Herald", 10, 8, 4, 8, 20, "Prints what the town believes.") with { Income = 11000, Price = 2500 },
            Civic(SiteKind.Warehouse, "Freight Warehouse", 16, 11, 3, 6, 18, "Crates nobody counts too carefully.") with { Income = 12000 },
            Civic(SiteKind.Factory, "Northfield Packing Plant", 16, 12, 3, 6, 18, "Shift work for half the town.") with { Income = 20000 },
            Civic(SiteKind.Headquarters, "Your Sanctum", 14, 14, 6, 0, 24, "Home of the Faithful."),
            Open(SiteKind.TownSquare, "Town Square", 28, 18, "The heart of town. People linger here."),
            Open(SiteKind.Park, "Willow Park", 30, 20, "A pond, a gazebo and idle afternoons."),
            Open(SiteKind.Cemetery, "Old Cemetery", 9, 13, "The dead keep their own counsel."),
            Open(SiteKind.Billboard, "Billboard", 4, 3, "Space for a message."),
        ];
        byKind = All.ToDictionary(type => type.Kind);
        Metropolis =
        [
            Tower(SiteKind.Apartments, "Tower", 16, 12, 6, 4, 1) with { Looks = 3, Residents = 22, Doubles = 6, Blurb = "Hundreds of lives stacked in concrete." },
            Tower(SiteKind.Motel, "Grand Hotel", 22, 13, 10, 5, 3) with { Residents = 20, Doubles = 0, Blurb = "Marble, bellhops and a different guest every night." },
            Tower(SiteKind.Mansion, "Penthouse Tower", 16, 13, 7, 3, 1) with { Looks = 2, Residents = 12, Doubles = 6, Blurb = "The top floors belong to old money." },
            Tower(SiteKind.Diner, "Diner", 12, 11, 5, 3, 1),
            Tower(SiteKind.Supermarket, "Galleria Department Store", 26, 13, 12, 3, 3) with { Blurb = "Ten floors of everything anyone could want." },
            Tower(SiteKind.GasStation, "Fuel Plaza", 16, 13, 6, 2, 1),
            Tower(SiteKind.Bar, "Tap Tower", 12, 11, 5, 3, 1),
            Tower(SiteKind.Laundromat, "Laundromat", 12, 11, 5, 3, 1),
            Tower(SiteKind.PawnShop, "Pawn Exchange", 11, 11, 5, 3, 1),
            Tower(SiteKind.Hardware, "Hardware Emporium", 18, 13, 8, 3, 1),
            Tower(SiteKind.Convenience, "Corner Shop", 12, 11, 5, 3, 1),
            Tower(SiteKind.Bank, "Harvest Tower", 18, 13, 8, 6, 4) with { Blurb = "Glass and steel full of other people's money." },
            Tower(SiteKind.PrintShop, "Print House", 12, 11, 5, 3, 1),
            Tower(SiteKind.AutoShop, "Parking Garage", 22, 13, 10, 4, 1) with { Blurb = "Seven decks of cars and one busy repair bay." },
            Tower(SiteKind.Nightclub, "Neon Palace", 16, 13, 7, 4, 1),
            Tower(SiteKind.TownHall, "City Hall", 26, 13, 12, 4, 3) with { Blurb = "The mayor, the council and a great many clerks." },
            Tower(SiteKind.PoliceStation, "Police Headquarters", 24, 13, 11, 4, 2) with { Blurb = "The law of the whole city, in one tower." },
            Tower(SiteKind.FireStation, "Fire Station", 20, 13, 9, 3, 2),
            Tower(SiteKind.Church, "Cathedral", 22, 26, 10, 1, 3) with { Blurb = "Twin spires over the oldest congregation in the city." },
            Tower(SiteKind.School, "City University", 26, 13, 12, 5, 3),
            Tower(SiteKind.Library, "Central Library", 20, 13, 9, 4, 3),
            Tower(SiteKind.Clinic, "General Hospital", 26, 13, 12, 6, 4) with { Blurb = "Sixteen floors of the sick and the people who tend them." },
            Tower(SiteKind.PostOffice, "Central Post Office", 22, 13, 10, 3, 2),
            Tower(SiteKind.RadioStation, "Radio Tower", 12, 12, 5, 4, 2),
            Tower(SiteKind.Newspaper, "Chronicle Building", 18, 13, 8, 5, 3),
            Tower(SiteKind.Cafe, "Cafe", 12, 11, 5, 3, 1),
            Tower(SiteKind.BurgerBar, "Burger Tower", 14, 11, 6, 3, 1),
            Tower(SiteKind.Cinema, "Multiplex", 22, 13, 10, 3, 1),
            Tower(SiteKind.Gym, "Fitness Tower", 16, 12, 7, 3, 1),
            Tower(SiteKind.Warehouse, "Freight Depot", 26, 13, 12, 3, 1),
            Tower(SiteKind.Factory, "Northfield Works", 26, 13, 12, 3, 1),
        ];
        byMetropolitanKind = Metropolis.ToDictionary(type => type.Kind);
    }

    /// <inheritdoc />
    public IReadOnlyList<SiteType> All { get; }

    /// <inheritdoc />
    public IReadOnlyList<SiteType> Metropolis { get; }

    /// <inheritdoc />
    public SiteType Get(SiteKind kind)
        => byKind[kind];

    /// <inheritdoc />
    public SiteType Metropolitan(SiteKind kind)
        => byMetropolitanKind.GetValueOrDefault(kind) ?? byKind[kind];

    private SiteType Tower(SiteKind kind, string name, int width, int depth, int door, int storeys, int staffing)
    {
        SiteType small = byKind[kind];
        return small with
        {
            Name = name,
            Width = width,
            Depth = depth,
            Door = door,
            Metropolitan = true,
            Storeys = storeys,
            Staffing = staffing,
            Protection = small.Protection * staffing,
            Income = small.Income * staffing,
            Price = small.Price * staffing,
        };
    }

    private SiteType Home(SiteKind kind, string name, int width, int depth, int door, int residents, int doubles = 0)
        => new() { Kind = kind, Name = name, Width = width, Depth = depth, Door = door, Residents = residents, Doubles = doubles, OpenHour = 0, CloseHour = 24, Blurb = "Somebody's home." };

    private SiteType Shop(SiteKind kind, string name, int width, int depth, int door, int open, int close, string blurb)
        => new() { Kind = kind, Name = name, Width = width, Depth = depth, Door = door, Public = true, OpenHour = open, CloseHour = close, Blurb = blurb };

    private SiteType Civic(SiteKind kind, string name, int width, int depth, int door, int open, int close, string blurb)
        => new() { Kind = kind, Name = name, Width = width, Depth = depth, Door = door, OpenHour = open, CloseHour = close, Blurb = blurb };

    private SiteType Open(SiteKind kind, string name, int width, int depth, string blurb)
        => new() { Kind = kind, Name = name, Width = width, Depth = depth, Door = width / 2, Outdoor = true, Public = true, OpenHour = 0, CloseHour = 24, Blurb = blurb };
}
