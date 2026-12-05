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
        SiteKind[] houses = [SiteKind.House1, SiteKind.House2, SiteKind.House3, SiteKind.House4, SiteKind.Apartments, SiteKind.Motel, SiteKind.Tent, SiteKind.Trailer, SiteKind.Mansion];
        All =
        [
            new() { Kind = DutyKind.Beg, Passers = true, Outside = true, Sidewalk = true, ByHand = true, Pose = Pose.Offer, Name = "Beg for Change", Doing = "Begging", ReputationLevel = 1, Places = [SiteKind.TownSquare, SiteKind.Park, SiteKind.Supermarket, SiteKind.GasStation, SiteKind.Convenience, SiteKind.Diner, SiteKind.Bank, SiteKind.Church, SiteKind.Cafe, SiteKind.BurgerBar, SiteKind.Cinema], Yields = new Dictionary<Goods, double> { [Goods.Money] = 3.5 }, Description = "Hold out your hand. Pays by who has time to stop: good money when the streets are full, next to nothing in the small hours." },
            new() { Kind = DutyKind.Dig, Pose = Pose.Search, Outside = true, Beside = [PropKind.Dumpster, PropKind.TrashCan], Name = "Search the Trash", Doing = "Searching the trash", ReputationLevel = 2, Skill = Skill.Stealth, Places = [.. houses, SiteKind.Supermarket, SiteKind.Diner, SiteKind.Factory, SiteKind.Warehouse, SiteKind.Cafe, SiteKind.BurgerBar, SiteKind.Cinema], Yields = new Dictionary<Goods, double> { [Goods.Money] = 1.5, [Goods.Supplies] = 0.5 }, Description = "Bins tell on people: learn who lives or works there and what they lack, without meeting them. Some loose change too." },
            new() { Kind = DutyKind.OddJobs, Pose = Pose.Sweep, Outside = true, Name = "Odd Jobs", Doing = "Working odd jobs", ReputationLevel = 3, Skill = Skill.Muscle, Places = [SiteKind.Hardware, SiteKind.Warehouse, SiteKind.Factory, SiteKind.Diner, SiteKind.AutoShop, SiteKind.Cafe, SiteKind.BurgerBar], Yields = new Dictionary<Goods, double> { [Goods.Money] = 4.5 }, Description = "Honest labor, for now. The same pay at any hour, busy street or empty." },
            new() { Kind = DutyKind.Pamphlets, Outside = true, Sidewalk = true, Pose = Pose.Offer, Name = "Hand Out Pamphlets", Doing = "Handing out pamphlets", ReputationLevel = 3, Places = crowds, Crowded = true, Yields = new Dictionary<Goods, double> { [Goods.Money] = 0.5 }, Uses = new Dictionary<Goods, double> { [Goods.Pamphlets] = 4 }, Description = "Learn who in a crowd is listening. Paper in your own hands, or an Acolyte's, warms them to you too. Work for the daytime, when people are out." },
            new() { Kind = DutyKind.Print, WhenOpen = true, Name = "Print Pamphlets", Doing = "Printing", ReputationLevel = 3, Places = [SiteKind.PrintShop], AtHome = true, Yields = new Dictionary<Goods, double> { [Goods.Pamphlets] = 12 }, Uses = new Dictionary<Goods, double> { [Goods.Money] = 6 }, Description = "Fresh pamphlets, until there are sixty, while the print shop is open. Your home can print them at any hour once it has a press." },
            new() { Kind = DutyKind.DoorKnocking, Outside = true, Name = "Knock on Doors", Doing = "Knocking on doors", ReputationLevel = 3, Places = houses, Crowded = true, Indoors = true, Leader = Leader.Trusted, Followers = 2, Description = "\"Have you heard what waits below?\" Costs nothing and wins more trust than paper, if somebody is home." },
            new() { Kind = DutyKind.Sermon, ByHand = true, Pose = Pose.Cheer, Name = "Street Sermon", Doing = "Preaching", ReputationLevel = 5, Places = [SiteKind.TownSquare, SiteKind.Park], Crowded = true, Leader = Leader.Trusted, Followers = 4, Description = "Climb on a crate and tell them what is coming. Everyone nearby hears, and some drop money in the hat." },
            new() { Kind = DutyKind.BakeSale, Passers = true, Outside = true, Sidewalk = true, ByHand = true, Pose = Pose.Offer, Name = "Bake Sale", Doing = "Selling baking", ReputationLevel = 4, Places = [SiteKind.TownSquare, SiteKind.Church, SiteKind.Supermarket], Crowded = true, Yields = new Dictionary<Goods, double> { [Goods.Money] = 10 }, Uses = new Dictionary<Goods, double> { [Goods.Supplies] = 0.5 }, Description = "Nobody suspects a lemon square. Raises money and goodwill, best when people are out." },
            new() { Kind = DutyKind.NightRecruiting, Pose = Pose.Talk, Name = "Work the Bar", Doing = "Working the bar", ReputationLevel = 5, Places = [SiteKind.Bar, SiteKind.Nightclub], Crowded = true, Indoors = true, Leader = Leader.Trusted, Followers = 6, Uses = new Dictionary<Goods, double> { [Goods.Money] = 5 }, Description = "Buy a round and listen to the lonely. Takes trust further than any other duty that reaches many at once. Busiest of an evening." },
            new() { Kind = DutyKind.Scavenge, Pose = Pose.Search, Outside = true, Beside = [PropKind.Crates, PropKind.Barrel], Name = "Scavenge Materials", Doing = "Scavenging", ReputationLevel = 4, Skill = Skill.Stealth, Places = [SiteKind.Warehouse, SiteKind.Factory, SiteKind.AutoShop], Yields = new Dictionary<Goods, double> { [Goods.Supplies] = 2 }, Description = "Lumber, fabric, paint: everything a house of worship needs." },
            new() { Kind = DutyKind.Shoplift, WhenOpen = true, Pose = Pose.Browse, Name = "Shoplift", Doing = "Shoplifting", ReputationLevel = 6, Skill = Skill.Stealth, Places = [SiteKind.Supermarket, SiteKind.Convenience, SiteKind.Hardware], Yields = new Dictionary<Goods, double> { [Goods.Money] = 6, [Goods.Supplies] = 2 }, Heat = 0.6, Description = "The first small offering is never paid for. Only while the shops are open." },
            new() { Kind = DutyKind.Pickpocket, Passers = true, ByHand = true, Pose = Pose.None, Name = "Pick Pockets", Doing = "Picking pockets", ReputationLevel = 6, Skill = Skill.Stealth, Places = [SiteKind.TownSquare, SiteKind.Park, SiteKind.Diner, SiteKind.Nightclub, SiteKind.Cinema, SiteKind.BurgerBar], Crowded = true, Yields = new Dictionary<Goods, double> { [Goods.Money] = 15 }, Heat = 1, Description = "Crowds are generous when they are not looking. Thin streets mean thin pickings." },
            new() { Kind = DutyKind.Reagents, Pose = Pose.Search, Beside = [PropKind.Gravestone1, PropKind.Gravestone2], Name = "Gather Reagents", Doing = "Gathering reagents", ReputationLevel = 9, Skill = Skill.Occult, Places = [SiteKind.Cemetery], Yields = new Dictionary<Goods, double> { [Goods.Essence] = 0.5 }, Heat = 0.2, Description = "Grave moss and coffin nails hold a little essence, more of it after dark." },
            new() { Kind = DutyKind.Befriend, Name = "Win Over", Doing = "Winning over", ReputationLevel = 1, ForPerson = true, Leader = Leader.Trusted, Description = "Stay with somebody until they trust you." },
            new() { Kind = DutyKind.Rite, Name = "Hold Rites", Doing = "Holding rites", ReputationLevel = 2, Skill = Skill.Charm, ForPerson = true, Leader = Leader.Trusted, Uses = new Dictionary<Goods, double> { [Goods.Money] = 2 }, Description = "Candles, chanting and no clocks, at your home, until they are yours." },
        ];
        byKind = All.ToDictionary(duty => duty.Kind);
    }

    /// <inheritdoc />
    public IReadOnlyList<DutyDefinition> All { get; }

    /// <inheritdoc />
    public IReadOnlyList<ApproachDefinition> Approaches { get; } =
    [
        new() { Approach = Approach.Talk, Name = "Talk", ReputationLevel = 1, Strength = 6, Description = "Free. Learns who they are, then builds a little trust, but only so far." },
        new() { Approach = Approach.Coffee, Name = "Coffee", ReputationLevel = 2, Price = 3, Strength = 10, Description = "Something warm, and somebody who asks how they are." },
        new() { Approach = Approach.Meal, Name = "Meals", ReputationLevel = 2, Price = 7, Strength = 16, Description = "Sit with them over plates of something good." },
        new() { Approach = Approach.Present, Name = "Presents", ReputationLevel = 4, Price = 20, Strength = 24, Description = "Things chosen with care, from what you have learned of them." },
        new() { Approach = Approach.Lavish, Name = "Lavish gifts", ReputationLevel = 7, Price = 60, Strength = 36, Description = "What it takes to turn an important head." },
    ];

    /// <inheritdoc />
    public DutyDefinition Get(DutyKind kind)
        => byKind[kind];

    /// <inheritdoc />
    public ApproachDefinition Get(Approach approach)
        => Approaches[(int)approach];
}
