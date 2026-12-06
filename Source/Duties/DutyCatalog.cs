namespace Markwardt.CultManager;

/// <summary>
/// What duties there are.
/// </summary>
internal interface IDutyCatalog
{
    /// <summary>
    /// Gets every kind of duty.
    /// </summary>
    IReadOnlyList<DutyDefinition> All { get; }

    /// <summary>
    /// Gets every way of winning trust.
    /// </summary>
    IReadOnlyList<ApproachDefinition> Approaches { get; }

    /// <summary>
    /// Gets one kind of duty.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>It.</returns>
    DutyDefinition Get(DutyKind kind);

    /// <summary>
    /// Gets one way of winning trust.
    /// </summary>
    /// <param name="approach">Which.</param>
    /// <returns>It.</returns>
    ApproachDefinition Get(Approach approach);
}

/// <inheritdoc />
internal sealed class DutyCatalog : IDutyCatalog
{
    private readonly Dictionary<DutyKind, DutyDefinition> byKind;

    /// <summary>
    /// Initializes a new instance of the <see cref="DutyCatalog"/> class.
    /// </summary>
    public DutyCatalog()
    {
        SiteKind[] crowds = [SiteKind.TownSquare, SiteKind.Park, SiteKind.Supermarket, SiteKind.Diner, SiteKind.School, SiteKind.Church, SiteKind.Apartments, SiteKind.Motel, SiteKind.Factory, SiteKind.PostOffice, SiteKind.Library, SiteKind.Cafe, SiteKind.BurgerBar, SiteKind.Cinema, SiteKind.Gym];
        SiteKind[] houses = [SiteKind.House1, SiteKind.House2, SiteKind.House3, SiteKind.House4, SiteKind.Apartments, SiteKind.Motel, SiteKind.Trailer, SiteKind.Mansion];
        // Wherever anybody sleeps or earns their keep can be looked into.
        SiteKind[] lives = [.. houses, SiteKind.PoliceStation, SiteKind.TownHall, SiteKind.Church, SiteKind.Diner, SiteKind.Bar, SiteKind.Nightclub, SiteKind.Supermarket, SiteKind.Bank, SiteKind.Library, SiteKind.RadioStation, SiteKind.Newspaper, SiteKind.Clinic, SiteKind.School, SiteKind.GasStation, SiteKind.Convenience, SiteKind.Hardware, SiteKind.PrintShop, SiteKind.PawnShop, SiteKind.Laundromat, SiteKind.AutoShop, SiteKind.PostOffice, SiteKind.FireStation, SiteKind.Warehouse, SiteKind.Factory, SiteKind.Cafe, SiteKind.BurgerBar, SiteKind.Cinema, SiteKind.Gym];
        All =
        [
            new() { Kind = DutyKind.Beg, Passers = true, Outside = true, Sidewalk = true, ByHand = true, Pose = Pose.Offer, Name = "Beg for Change", Doing = "Begging", ReputationLevel = 1, Places = [SiteKind.TownSquare, SiteKind.Park, SiteKind.Supermarket, SiteKind.GasStation, SiteKind.Convenience, SiteKind.Diner, SiteKind.Bank, SiteKind.Church, SiteKind.Cafe, SiteKind.BurgerBar, SiteKind.Cinema], Yields = new Dictionary<Goods, double> { [Goods.Funds] = 3.5 }, Description = $"Hold out your hand. A trickle of {Icon.Funds.Glyph}, whenever you are up." },
            new() { Kind = DutyKind.Dig, Pose = Pose.Search, Outside = true, Beside = [PropKind.Dumpster, PropKind.TrashCan], Name = "Search Trash", Doing = "Searching trash", ReputationLevel = 1, Uncovers = 0, Search = 30, Skill = Skill.Stealth, Places = lives, Yields = new Dictionary<Goods, double> { [Goods.Funds] = 1.5, [Goods.Supplies] = 0.5 }, Description = $"Bins tell on people: finds out about the overlooked, drifters and the retired, who live or work there. A few {Icon.Funds.Glyph} too." },
            new() { Kind = DutyKind.StakeOut, Pose = Pose.Read, Outside = true, Name = "Stake Out", Doing = "Staking out", ReputationLevel = 3, Uncovers = 1, Search = 45, Skill = Skill.Stealth, Places = lives, Uses = new Dictionary<Goods, double> { [Goods.Funds] = 3 }, Description = "Watch who comes and goes, over bad coffee: finds out about ordinary folk, and anybody less." },
            new() { Kind = DutyKind.AskAround, Pose = Pose.Talk, Outside = true, Name = "Ask Around", Doing = "Asking around", ReputationLevel = 5, Uncovers = 2, Search = 60, Places = lives, Followers = 2, Uses = new Dictionary<Goods, double> { [Goods.Funds] = 30 }, Description = "Buy talk from neighbors who would only tell a congregation: finds out about the respected, and anybody less." },
            new() { Kind = DutyKind.Informant, Pose = Pose.Offer, Outside = true, Name = "Pay Informants", Doing = "Paying informants", ReputationLevel = 7, Uncovers = 3, Search = 60, Places = lives, Followers = 4, Uses = new Dictionary<Goods, double> { [Goods.Funds] = 300 }, Description = "Somebody close always has a price: finds out about owners and officials, and anybody less." },
            new() { Kind = DutyKind.Wiretap, Pose = Pose.Phone, Outside = true, Name = "Tap Phones", Doing = "Tapping phones", ReputationLevel = 10, Uncovers = 4, Search = 60, Skill = Skill.Stealth, Difficulty = 3, Places = lives, Followers = 8, Uses = new Dictionary<Goods, double> { [Goods.Funds] = 2500 }, Heat = 0.8, Description = "Wires, a van and patience: finds out about even the heads of the town. Against the law." },
            new() { Kind = DutyKind.OddJobs, Pose = Pose.Sweep, Outside = true, Name = "Odd Jobs", Doing = "Working odd jobs", ReputationLevel = 3, Skill = Skill.Muscle, Places = [SiteKind.Hardware, SiteKind.Warehouse, SiteKind.Factory, SiteKind.Diner, SiteKind.AutoShop, SiteKind.Cafe, SiteKind.BurgerBar], Yields = new Dictionary<Goods, double> { [Goods.Funds] = 4.5 }, Description = "Honest labor, for now. Pays better than begging." },
            new() { Kind = DutyKind.Pamphlets, Outside = true, Sidewalk = true, Pose = Pose.Offer, Name = $"Hand Out {Icon.Pamphlets.Glyph}", Doing = $"Handing out {Icon.Pamphlets.Glyph}", ReputationLevel = 3, Places = crowds, Crowded = true, Hearers = 3, Trust = 4, Opinion = 0.2, Yields = new Dictionary<Goods, double> { [Goods.Funds] = 0.5 }, Uses = new Dictionary<Goods, double> { [Goods.Pamphlets] = 4 }, Description = "Gets the cult noticed. Paper in your own hands, or an Acolyte's, warms those you have found out about too." },
            new() { Kind = DutyKind.Print, WhenOpen = true, Pose = Pose.Work, Name = $"Print {Icon.Pamphlets.Glyph}", Doing = "Printing", ReputationLevel = 3, Places = [SiteKind.PrintShop], AtHome = true, Yields = new Dictionary<Goods, double> { [Goods.Pamphlets] = 12 }, Uses = new Dictionary<Goods, double> { [Goods.Funds] = 6 }, Description = $"Fresh {Icon.Pamphlets.Glyph}, until there are sixty." },
            new() { Kind = DutyKind.DoorKnocking, Outside = true, Name = "Knock on Doors", Doing = "Knocking on doors", ReputationLevel = 3, Places = houses, Crowded = true, Indoors = true, Leader = Leader.Trusted, Followers = 2, Hearers = 2, Trust = 8, Limit = 60, Opinion = 0.2, Description = "\"Have you heard what waits below?\" Costs nothing, and takes a couple further than paper does." },
            new() { Kind = DutyKind.Sermon, ByHand = true, Pose = Pose.Cheer, Name = "Street Sermon", Doing = "Preaching", ReputationLevel = 5, Places = [SiteKind.TownSquare, SiteKind.Park], Crowded = true, Leader = Leader.Trusted, Followers = 4, Hearers = 6, Trust = 3, Opinion = 0.5, Yields = new Dictionary<Goods, double> { [Goods.Funds] = 15 }, Description = "Climb on a crate and tell them what is coming. The whole town hears of it, and the hat fills up." },
            new() { Kind = DutyKind.BakeSale, Passers = true, Outside = true, Sidewalk = true, ByHand = true, Pose = Pose.Offer, Name = "Bake Sale", Doing = "Selling baking", ReputationLevel = 4, Places = [SiteKind.TownSquare, SiteKind.Church, SiteKind.Supermarket], Crowded = true, Hearers = 2, Trust = 1.5, Opinion = 0.06, Yields = new Dictionary<Goods, double> { [Goods.Funds] = 50 }, Uses = new Dictionary<Goods, double> { [Goods.Supplies] = 0.5 }, Description = $"Nobody suspects a lemon square. Raises {Icon.Funds.Glyph} and goodwill." },
            new() { Kind = DutyKind.Busk, Passers = true, Outside = true, Sidewalk = true, ByHand = true, Pose = Pose.Cheer, Name = "Busk", Doing = "Singing for coins", ReputationLevel = 3, Skill = Skill.Charm, Places = [SiteKind.TownSquare, SiteKind.Park, SiteKind.Cinema, SiteKind.Cafe, SiteKind.BurgerBar, SiteKind.Nightclub], Crowded = true, Hearers = 2, Trust = 1, Opinion = 0.1, Yields = new Dictionary<Goods, double> { [Goods.Funds] = 12 }, Description = $"A hymn the town does not know is a hymn it hums. Earns {Icon.Funds.Glyph} and goodwill." },
            new() { Kind = DutyKind.NightRecruiting, Pose = Pose.Talk, Name = "Work the Bar", Doing = "Working the bar", ReputationLevel = 5, Places = [SiteKind.Bar, SiteKind.Nightclub], Crowded = true, Indoors = true, Leader = Leader.Trusted, Followers = 6, Hearers = 2, Trust = 8, Limit = 80, Opinion = 0.3, Uses = new Dictionary<Goods, double> { [Goods.Funds] = 25 }, Description = "Buy a round and listen to the lonely. Takes trust further than any other duty that reaches several at once." },
            new() { Kind = DutyKind.Scavenge, Pose = Pose.Search, Outside = true, Beside = [PropKind.Crates, PropKind.Barrel], Name = "Scavenge Materials", Doing = "Scavenging", ReputationLevel = 4, Skill = Skill.Stealth, Places = [SiteKind.Warehouse, SiteKind.Factory, SiteKind.AutoShop], Yields = new Dictionary<Goods, double> { [Goods.Supplies] = 2 }, Description = "Lumber, fabric, paint: everything a house of worship needs." },
            new() { Kind = DutyKind.Shoplift, WhenOpen = true, Pose = Pose.Browse, Name = "Shoplift", Doing = "Shoplifting", ReputationLevel = 6, Skill = Skill.Stealth, Places = [SiteKind.Supermarket, SiteKind.Convenience, SiteKind.Hardware], Yields = new Dictionary<Goods, double> { [Goods.Funds] = 150, [Goods.Supplies] = 2 }, Heat = 0.6, Description = "The first small offering is never paid for." },
            new() { Kind = DutyKind.Pickpocket, Passers = true, ByHand = true, Pose = Pose.None, Name = "Pick Pockets", Doing = "Picking pockets", ReputationLevel = 6, Skill = Skill.Stealth, Places = [SiteKind.TownSquare, SiteKind.Park, SiteKind.Diner, SiteKind.Nightclub, SiteKind.Cinema, SiteKind.BurgerBar], Crowded = true, Yields = new Dictionary<Goods, double> { [Goods.Funds] = 375 }, Heat = 1, Description = "Crowds are generous when they are not looking." },
            new() { Kind = DutyKind.Reagents, Pose = Pose.Search, Beside = [PropKind.Gravestone1, PropKind.Gravestone2], Name = "Gather Reagents", Doing = "Gathering reagents", ReputationLevel = 9, Skill = Skill.Occult, Places = [SiteKind.Cemetery], Yields = new Dictionary<Goods, double> { [Goods.Essence] = 0.5 }, Heat = 0.2, Description = $"Grave moss and coffin nails hold a little {Icon.Essence.Glyph}." },
            new() { Kind = DutyKind.Befriend, Name = "Win Over", Doing = "Winning over", ReputationLevel = 1, ForPerson = true, Leader = Leader.Trusted, Description = "Stay with somebody until they trust you." },
            new() { Kind = DutyKind.Rite, Name = "Hold Rites", Doing = "Holding rites", ReputationLevel = 2, Skill = Skill.Charm, ForPerson = true, Leader = Leader.Trusted, Uses = new Dictionary<Goods, double> { [Goods.Funds] = 2 }, Description = "Candles, chanting and no clocks, at your home, until they are yours." },
        ];
        byKind = All.ToDictionary(duty => duty.Kind);
    }

    /// <inheritdoc />
    public IReadOnlyList<DutyDefinition> All { get; }

    /// <inheritdoc />
    public IReadOnlyList<ApproachDefinition> Approaches { get; } =
    [
        new() { Approach = Approach.Talk, Name = "Talk", ReputationLevel = 1, Strength = 6, Description = "Free. Builds a little trust, but only so far." },
        new() { Approach = Approach.Coffee, Name = "Coffee", ReputationLevel = 2, Price = 3, Strength = 10, Description = "Something warm, and somebody who asks how they are." },
        new() { Approach = Approach.Meal, Name = "Meals", ReputationLevel = 2, Price = 7, Strength = 16, Description = "Sit with them over plates of something good." },
        new() { Approach = Approach.Present, Name = "Presents", ReputationLevel = 4, Price = 100, Strength = 24, Description = "Things chosen with care, from what you have learned of them." },
        new() { Approach = Approach.Lavish, Name = "Lavish gifts", ReputationLevel = 7, Price = 1500, Strength = 36, Description = "What it takes to turn an important head." },
    ];

    /// <inheritdoc />
    public DutyDefinition Get(DutyKind kind)
        => byKind[kind];

    /// <inheritdoc />
    public ApproachDefinition Get(Approach approach)
        => Approaches[(int)approach];
}
