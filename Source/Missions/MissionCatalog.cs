namespace Markwardt.CultManager;

/// <summary>
/// Every mission the cult can learn to run.
/// </summary>
internal interface IMissionCatalog
{
    /// <summary>
    /// Gets all missions in the order they are learned.
    /// </summary>
    IReadOnlyList<MissionDefinition> All { get; }

    /// <summary>
    /// Gets one mission.
    /// </summary>
    /// <param name="kind">Which.</param>
    /// <returns>Its facts.</returns>
    MissionDefinition Get(MissionKind kind);
}

/// <inheritdoc />
internal sealed class MissionCatalog : IMissionCatalog
{
    private readonly Dictionary<MissionKind, MissionDefinition> byKind;

    /// <summary>
    /// Initializes a new instance of the <see cref="MissionCatalog"/> class.
    /// </summary>
    public MissionCatalog()
    {
        SiteKind[] crowds = [SiteKind.TownSquare, SiteKind.Park, SiteKind.Supermarket, SiteKind.Diner, SiteKind.School, SiteKind.Church, SiteKind.Apartments, SiteKind.Motel, SiteKind.Factory, SiteKind.PostOffice, SiteKind.Library];
        SiteKind[] open = [SiteKind.TownSquare, SiteKind.Park];
        SiteKind[] houses = [SiteKind.House1, SiteKind.House2, SiteKind.House3, SiteKind.House4, SiteKind.Apartments, SiteKind.Motel];
        SiteKind[] businesses = [SiteKind.Laundromat, SiteKind.Diner, SiteKind.Convenience, SiteKind.PrintShop, SiteKind.Hardware, SiteKind.GasStation, SiteKind.PawnShop, SiteKind.AutoShop, SiteKind.Motel, SiteKind.Bar, SiteKind.Nightclub];
        All =
        [
            new() { Kind = MissionKind.Pamphlets, Name = "Hand Out Pamphlets", Stage = 1, Targets = crowds, MaxTeam = 3, Duration = 90, Pamphlets = 10, Difficulty = 1, Description = "Press your truth into the hands of passers-by. The busier the place, the more it reaches." },
            new() { Kind = MissionKind.HaveAWord, Name = "Have a Word", Stage = 1, AtPerson = true, Duration = 45, Difficulty = 1, Description = "Follow one soul and talk until they listen. Click someone in town to choose them." },
            new() { Kind = MissionKind.Panhandle, Name = "Panhandle", Stage = 1, Targets = [SiteKind.TownSquare, SiteKind.Supermarket, SiteKind.GasStation, SiteKind.Convenience, SiteKind.Bank], MaxTeam = 3, Duration = 120, Difficulty = 1, Description = "Spare change adds up." },
            new() { Kind = MissionKind.Print, Name = "Print Pamphlets", Stage = 1, Targets = [SiteKind.PrintShop, SiteKind.Headquarters], Duration = 45, Money = 15, Certain = true, Description = "Thirty fresh pamphlets. The sanctum can print them once it has a press." },
            new() { Kind = MissionKind.DumpsterDive, Name = "Dumpster Dive", Stage = 1, Targets = [SiteKind.Supermarket, SiteKind.Diner, SiteKind.Factory, SiteKind.Apartments], MaxTeam = 2, Duration = 60, Skill = Skill.Stealth, Difficulty = 1, Description = "What the town throws away, the faithful put to use." },
            new() { Kind = MissionKind.Sermon, Name = "Street Sermon", Stage = 2, Targets = open, MaxTeam = 4, Duration = 120, Difficulty = 2, NeedsProphet = true, Description = "Climb on a crate and tell them what is coming. Everyone nearby hears." },
            new() { Kind = MissionKind.DoorKnocking, Name = "Knock on Doors", Stage = 2, Targets = houses, MaxTeam = 2, Duration = 60, Difficulty = 2, Description = "\"Have you heard what waits below?\" Best when somebody is home." },
            new() { Kind = MissionKind.Meeting, Name = "Hold a Meeting", Stage = 3, Targets = [SiteKind.Headquarters], MaxTeam = 6, Duration = 120, Supplies = 2, NeedsProphet = true, Timing = Timing.Evening, Certain = true, Description = "An evening of coffee and revelation. The curious are invited and come if they can." },
            new() { Kind = MissionKind.OddJobs, Name = "Odd Jobs", Stage = 3, Targets = [SiteKind.Hardware, SiteKind.Warehouse, SiteKind.Factory, SiteKind.Diner, SiteKind.AutoShop], MaxTeam = 4, Duration = 180, Skill = Skill.Muscle, Difficulty = 1, Description = "Honest labor, for now." },
            new() { Kind = MissionKind.Collection, Name = "Collection Plate", Stage = 4, Targets = [SiteKind.Headquarters], Duration = 60, Certain = true, Timing = Timing.Evening, Description = "Each follower gives what they can. Once a day." },
            new() { Kind = MissionKind.BakeSale, Name = "Bake Sale", Stage = 4, Targets = [SiteKind.TownSquare, SiteKind.Church, SiteKind.Supermarket], MaxTeam = 3, Duration = 150, Supplies = 3, Difficulty = 2, Description = "Nobody suspects a lemon square. Raises money and goodwill." },
            new() { Kind = MissionKind.Scavenge, Name = "Scavenge Materials", Stage = 5, Targets = [SiteKind.Warehouse, SiteKind.Factory, SiteKind.AutoShop], MaxTeam = 3, Duration = 120, Skill = Skill.Stealth, Difficulty = 2, Description = "Lumber, fabric, paint: everything a house of worship needs." },
            new() { Kind = MissionKind.NightRecruiting, Name = "Work the Bar", Stage = 5, Targets = [SiteKind.Bar, SiteKind.Nightclub], MaxTeam = 3, Duration = 120, Money = 20, Timing = Timing.Evening, Difficulty = 2, Description = "Buy a round and listen to the lonely." },
            new() { Kind = MissionKind.Shoplift, Name = "Shoplift", Stage = 6, Targets = [SiteKind.Supermarket, SiteKind.Convenience, SiteKind.Hardware], MaxTeam = 2, Duration = 45, Skill = Skill.Stealth, Difficulty = 2, Heat = 4, Description = "The first small offering is never paid for." },
            new() { Kind = MissionKind.Pickpocket, Name = "Pick Pockets", Stage = 6, Targets = [SiteKind.TownSquare, SiteKind.Park, SiteKind.Diner, SiteKind.Nightclub], MaxTeam = 2, Duration = 90, Skill = Skill.Stealth, Difficulty = 2, Heat = 5, Description = "Crowds are generous when they are not looking." },
            new() { Kind = MissionKind.Burglary, Name = "Burgle a House", Stage = 7, Targets = houses, MaxTeam = 3, Duration = 90, Skill = Skill.Stealth, Difficulty = 3, Heat = 10, Description = "Easiest after dark with nobody home. Check who is in." },
            new() { Kind = MissionKind.Bail, Name = "Post Bail", Stage = 6, Targets = [SiteKind.PoliceStation], Duration = 30, Money = 150, Certain = true, Description = "Buy back every jailed follower. $150 buys the lot." },
            new() { Kind = MissionKind.Racket, Name = "Offer Protection", Stage = 8, Targets = businesses, MaxTeam = 4, Duration = 75, Skill = Skill.Muscle, Difficulty = 3, Heat = 8, Description = "A business that pays every day suffers no unfortunate accidents." },
            new() { Kind = MissionKind.TakeOver, Name = "Take Over a Business", Stage = 9, Targets = businesses, MaxTeam = 3, Duration = 120, Difficulty = 3, Heat = 3, Description = "Persuade the owner of a protected business to sell. Owned businesses earn every day." },
            new() { Kind = MissionKind.Smuggling, Name = "Move Contraband", Stage = 10, Targets = [SiteKind.Warehouse, SiteKind.GasStation, SiteKind.AutoShop], MinTeam = 2, MaxTeam = 5, Duration = 180, Skill = Skill.Stealth, Difficulty = 4, Heat = 12, Timing = Timing.Night, Description = "Trucks that arrive full and leave empty." },
            new() { Kind = MissionKind.BankJob, Name = "Rob the Bank", Stage = 10, Targets = [SiteKind.Bank], MinTeam = 3, MaxTeam = 6, Duration = 120, Money = 100, Skill = Skill.Muscle, Difficulty = 6, Heat = 30, Description = "One great offering. Plan carefully." },
            new() { Kind = MissionKind.StealCodex, Name = "Steal the Black Codex", Stage = 11, Targets = [SiteKind.Library], MinTeam = 2, MaxTeam = 4, Duration = 120, Skill = Skill.Stealth, Difficulty = 4, Heat = 12, Timing = Timing.Night, Description = "Beneath the library, behind a locked grate, the book is waiting." },
            new() { Kind = MissionKind.MidnightRite, Name = "Midnight Rite", Stage = 12, Targets = [SiteKind.Headquarters, SiteKind.Cemetery], MinTeam = 3, MaxTeam = 8, Duration = 150, Supplies = 5, Skill = Skill.Occult, Difficulty = 3, NeedsProphet = true, Timing = Timing.Night, Description = "Speak the names. Something answers with essence." },
            new() { Kind = MissionKind.Reagents, Name = "Gather Reagents", Stage = 12, Targets = [SiteKind.Cemetery], MaxTeam = 3, Duration = 120, Skill = Skill.Occult, Difficulty = 2, Heat = 3, Description = "Grave moss and coffin nails hold a little essence." },
            new() { Kind = MissionKind.Curse, Name = "Lay a Curse", Stage = 13, Targets = [SiteKind.Church, SiteKind.PoliceStation, SiteKind.TownHall], MaxTeam = 4, Duration = 90, Essence = 8, Skill = Skill.Occult, Difficulty = 4, Description = "Sour the milk of those who speak against you. Police attention falters." },
            new() { Kind = MissionKind.Ambush, Name = "Ambush a Patrol", Stage = 14, Targets = [SiteKind.Park, SiteKind.Cemetery, SiteKind.Warehouse, SiteKind.GasStation], MinTeam = 3, MaxTeam = 8, Duration = 20, Skill = Skill.Muscle, Heat = 10, Fight = true, Description = "Draw officers to a quiet place and send them home bruised." },
            new() { Kind = MissionKind.Jailbreak, Name = "Jailbreak", Stage = 14, Targets = [SiteKind.PoliceStation], MinTeam = 2, MaxTeam = 5, Duration = 60, Essence = 5, Skill = Skill.Stealth, Difficulty = 5, Heat = 15, Description = "Free every jailed follower without paying a cent." },
            new() { Kind = MissionKind.StormPrecinct, Name = "Storm the Precinct", Stage = 15, Targets = [SiteKind.PoliceStation], MinTeam = 8, MaxTeam = 14, Duration = 20, Supplies = 15, Skill = Skill.Muscle, Heat = 20, Fight = true, NeedsProphet = true, Description = "Break the law's back in its own house. Bring your spells." },
            new() { Kind = MissionKind.Blackmail, Name = "Blackmail an Official", Stage = 16, Targets = [SiteKind.TownHall], MaxTeam = 3, Duration = 150, Money = 200, Skill = Skill.Stealth, Difficulty = 4, Heat = 6, Description = "Everyone on the council has something in a drawer." },
            new() { Kind = MissionKind.SeizeRadio, Name = "Seize the Airwaves", Stage = 17, Targets = [SiteKind.RadioStation], MinTeam = 2, MaxTeam = 6, Duration = 150, Money = 3000, Difficulty = 5, Heat = 5, Description = "Own the only voice on the air." },
            new() { Kind = MissionKind.BuyNewspaper, Name = "Buy the Herald", Stage = 17, Targets = [SiteKind.Newspaper], MaxTeam = 3, Duration = 120, Money = 2500, Difficulty = 4, Description = "What is printed is true." },
            new() { Kind = MissionKind.RaiseBillboard, Name = "Raise a Billboard", Stage = 17, Targets = [SiteKind.Billboard], MaxTeam = 3, Duration = 90, Money = 250, Supplies = 5, Certain = true, Description = "The Eye over the highway wins a little more of the town every day." },
            new() { Kind = MissionKind.Election, Name = "Election Day", Stage = 18, Targets = [SiteKind.TownHall], MinTeam = 3, MaxTeam = 10, Duration = 360, Money = 2000, Difficulty = 4, Description = "Put your own candidate in the mayor's chair. Support and blackmail decide it." },
            new() { Kind = MissionKind.Rally, Name = "Great Rally", Stage = 19, Targets = [SiteKind.TownSquare], MinTeam = 5, MaxTeam = 14, Duration = 180, Money = 300, Supplies = 10, NeedsProphet = true, Certain = true, Description = "Banners, bullhorns and the whole town in the square." },
            new() { Kind = MissionKind.FinalRite, Name = "The Final Rite", Stage = 20, Targets = [SiteKind.TownSquare], MinTeam = 12, MaxTeam = 30, Duration = 240, Essence = 100, Supplies = 30, Skill = Skill.Occult, NeedsProphet = true, Timing = Timing.Night, Certain = true, Description = "The town kneels. Then the city." },
        ];
        byKind = All.ToDictionary(mission => mission.Kind);
    }

    /// <inheritdoc />
    public IReadOnlyList<MissionDefinition> All { get; }

    /// <inheritdoc />
    public MissionDefinition Get(MissionKind kind)
        => byKind[kind];
}
