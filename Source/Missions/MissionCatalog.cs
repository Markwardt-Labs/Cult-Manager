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
            new() { Kind = MissionKind.Beg, Group = MissionGroup.Livelihood, Name = "Beg for Change", Stage = 1, Targets = [SiteKind.TownSquare, SiteKind.Park, SiteKind.Supermarket, SiteKind.GasStation, SiteKind.Convenience, SiteKind.Diner, SiteKind.Bank, SiteKind.Church], Duration = 60, Direct = true, Certain = true, Description = "Hold out your hand. A few dollars for an hour of pride." },
            new() { Kind = MissionKind.Talk, Group = MissionGroup.Recruiting, Name = "Talk", Stage = 2, AtPerson = true, Duration = 20, Direct = true, Certain = true, Strength = 12, Description = "Meet them and learn how open they are." },
            new() { Kind = MissionKind.Chat, Group = MissionGroup.Recruiting, Name = "Chat", Stage = 3, AtPerson = true, Duration = 30, Direct = true, Certain = true, Strength = 10, Description = "Pass the time. Builds a little trust, but only so far." },
            new() { Kind = MissionKind.Dig, Group = MissionGroup.Livelihood, Name = "Search the Trash", Stage = 3, Targets = [SiteKind.Supermarket, SiteKind.Diner, SiteKind.Factory, SiteKind.Apartments, SiteKind.Warehouse, SiteKind.Motel], Duration = 45, Direct = true, Certain = true, Description = "Cans, bottles and things people did not mean to lose." },
            new() { Kind = MissionKind.GiftCoffee, Group = MissionGroup.Recruiting, Name = "Buy a Coffee", Stage = 3, AtPerson = true, Duration = 15, Money = 3, Direct = true, Certain = true, Leader = Leader.Trusted, Strength = 14, Description = "Something warm, and somebody who asks how they are." },
            new() { Kind = MissionKind.GiftMeal, Group = MissionGroup.Recruiting, Name = "Buy a Hot Meal", Stage = 3, AtPerson = true, Duration = 45, Money = 10, Direct = true, Certain = true, Leader = Leader.Trusted, Strength = 28, Description = "Sit with them over a plate of something good." },
            new() { Kind = MissionKind.Ritual, Group = MissionGroup.Recruiting, Name = "Hold a Rite", Stage = 4, AtHome = true, Visits = true, Duration = 90, Money = 2, Direct = true, Certain = true, Leader = Leader.Trusted, Strength = 40, Description = "Candles, chanting and no clocks. Each rite takes a firmer hold." },
            new() { Kind = MissionKind.Pamphlets, Group = MissionGroup.Recruiting, Name = "Hand Out Pamphlets", Stage = 7, Targets = crowds, MaxTeam = 3, Duration = 90, Pamphlets = 10, Difficulty = 1, Description = "Learn who in a crowd is listening. The busier the place, the more it reaches." },
            new() { Kind = MissionKind.Print, Group = MissionGroup.Recruiting, Name = "Print Pamphlets", Stage = 7, Targets = [SiteKind.PrintShop], AtHome = true, Duration = 45, Money = 15, Certain = true, Direct = true, Description = "Thirty fresh pamphlets. Your home can print them once it has a press." },
            new() { Kind = MissionKind.OddJobs, Group = MissionGroup.Livelihood, Name = "Odd Jobs", Stage = 7, Targets = [SiteKind.Hardware, SiteKind.Warehouse, SiteKind.Factory, SiteKind.Diner, SiteKind.AutoShop], MaxTeam = 4, Duration = 180, Skill = Skill.Muscle, Difficulty = 1, Description = "Honest labor, for now. Pays far better than begging." },
            new() { Kind = MissionKind.DoorKnocking, Group = MissionGroup.Recruiting, Name = "Knock on Doors", Stage = 7, Targets = houses, MaxTeam = 2, Duration = 60, Difficulty = 2, Description = "\"Have you heard what waits below?\" Best when somebody is home." },
            new() { Kind = MissionKind.Meeting, Group = MissionGroup.Recruiting, Name = "Hold a Meeting", Stage = 8, AtHome = true, MaxTeam = 4, Duration = 120, Supplies = 2, Leader = Leader.Trusted, Timing = Timing.Evening, Certain = true, Description = "Those you know who trust you most come and trust you more: eight, and two more for each helper." },
            new() { Kind = MissionKind.GiftPresent, Group = MissionGroup.Recruiting, Name = "Give a Present", Stage = 8, AtPerson = true, Duration = 20, Money = 35, Direct = true, Certain = true, Leader = Leader.Trusted, Strength = 45, Description = "Something chosen with care, from what you have learned of them." },
            new() { Kind = MissionKind.Sermon, Group = MissionGroup.Recruiting, Name = "Street Sermon", Stage = 9, Targets = open, MaxTeam = 4, Duration = 120, Difficulty = 2, Leader = Leader.Trusted, Description = "Climb on a crate and tell them what is coming. Everyone nearby hears." },
            new() { Kind = MissionKind.Collection, Group = MissionGroup.Livelihood, Name = "Collection Plate", Stage = 9, AtHome = true, Duration = 60, Certain = true, Direct = true, Timing = Timing.Evening, Description = "Each follower gives what they can. Once a day." },
            new() { Kind = MissionKind.BakeSale, Group = MissionGroup.Livelihood, Name = "Bake Sale", Stage = 9, Targets = [SiteKind.TownSquare, SiteKind.Church, SiteKind.Supermarket], MaxTeam = 3, Duration = 150, Supplies = 3, Difficulty = 2, Description = "Nobody suspects a lemon square. Raises money and goodwill." },
            new() { Kind = MissionKind.Vigil, Group = MissionGroup.Recruiting, Name = "Hold a Vigil", Stage = 10, AtHome = true, MaxTeam = 3, Duration = 120, Money = 10, Supplies = 3, Leader = Leader.Trusted, Timing = Timing.Evening, Certain = true, Description = "A rite for everyone who already trusts you, up to six at once." },
            new() { Kind = MissionKind.NightRecruiting, Group = MissionGroup.Recruiting, Name = "Work the Bar", Stage = 10, Targets = [SiteKind.Bar, SiteKind.Nightclub], MaxTeam = 3, Duration = 120, Money = 20, Timing = Timing.Evening, Difficulty = 2, Description = "Buy a round and listen to the lonely." },
            new() { Kind = MissionKind.Scavenge, Group = MissionGroup.Livelihood, Name = "Scavenge Materials", Stage = 10, Targets = [SiteKind.Warehouse, SiteKind.Factory, SiteKind.AutoShop], MaxTeam = 3, Duration = 120, Skill = Skill.Stealth, Difficulty = 2, Description = "Lumber, fabric, paint: everything a house of worship needs." },
            new() { Kind = MissionKind.Shoplift, Group = MissionGroup.Crime, Name = "Shoplift", Stage = 11, Targets = [SiteKind.Supermarket, SiteKind.Convenience, SiteKind.Hardware], MaxTeam = 2, Duration = 45, Skill = Skill.Stealth, Difficulty = 2, Heat = 4, Description = "The first small offering is never paid for." },
            new() { Kind = MissionKind.Pickpocket, Group = MissionGroup.Crime, Name = "Pick Pockets", Stage = 11, Targets = [SiteKind.TownSquare, SiteKind.Park, SiteKind.Diner, SiteKind.Nightclub], MaxTeam = 2, Duration = 90, Skill = Skill.Stealth, Difficulty = 2, Heat = 5, Description = "Crowds are generous when they are not looking." },
            new() { Kind = MissionKind.Bail, Group = MissionGroup.Crime, Name = "Post Bail", Stage = 11, Targets = [SiteKind.PoliceStation], Duration = 30, Money = 150, Certain = true, Direct = true, Description = "Buy back every jailed follower. $150 buys the lot." },
            new() { Kind = MissionKind.Burglary, Group = MissionGroup.Crime, Name = "Burgle a House", Stage = 12, Targets = houses, MaxTeam = 3, Duration = 90, Skill = Skill.Stealth, Difficulty = 3, Heat = 10, Description = "Easiest after dark with nobody home. Check who is in." },
            new() { Kind = MissionKind.GiftLavish, Group = MissionGroup.Recruiting, Name = "Lavish Gift", Stage = 13, AtPerson = true, Duration = 30, Money = 150, Direct = true, Certain = true, Leader = Leader.Trusted, Strength = 70, Description = "What it takes to turn an important head." },
            new() { Kind = MissionKind.Racket, Group = MissionGroup.Crime, Name = "Offer Protection", Stage = 14, Targets = businesses, MaxTeam = 4, Duration = 75, Skill = Skill.Muscle, Difficulty = 3, Heat = 8, Description = "A business that pays every day suffers no unfortunate accidents." },
            new() { Kind = MissionKind.Smuggling, Group = MissionGroup.Crime, Name = "Move Contraband", Stage = 15, Targets = [SiteKind.Warehouse, SiteKind.GasStation, SiteKind.AutoShop], MinTeam = 2, MaxTeam = 5, Duration = 180, Skill = Skill.Stealth, Difficulty = 4, Heat = 12, Timing = Timing.Night, Description = "Trucks that arrive full and leave empty." },
            new() { Kind = MissionKind.BankJob, Group = MissionGroup.Crime, Name = "Rob the Bank", Stage = 15, Targets = [SiteKind.Bank], MinTeam = 3, MaxTeam = 6, Duration = 120, Money = 100, Skill = Skill.Muscle, Difficulty = 6, Heat = 30, Description = "One great offering. Plan carefully." },
            new() { Kind = MissionKind.StealCodex, Group = MissionGroup.Dark, Name = "Steal the Black Codex", Stage = 17, Targets = [SiteKind.Library], MinTeam = 2, MaxTeam = 4, Duration = 120, Skill = Skill.Stealth, Difficulty = 4, Heat = 12, Timing = Timing.Night, Description = "Beneath the library, behind a locked grate, the book is waiting." },
            new() { Kind = MissionKind.Offering, Group = MissionGroup.Dark, Name = "The Offering", Stage = 18, AtHome = true, Duration = 60, Certain = true, Hidden = true, Leader = Leader.Prophet, Timing = Timing.Night, Description = "Something goes down so that something may come up." },
            new() { Kind = MissionKind.MidnightRite, Group = MissionGroup.Dark, Name = "Midnight Rite", Awaits = "after your first offering", Stage = 18, Targets = [SiteKind.Cemetery], AtHome = true, MinTeam = 3, MaxTeam = 8, Duration = 150, Supplies = 5, Skill = Skill.Occult, Difficulty = 3, Leader = Leader.Trusted, Timing = Timing.Night, Description = "Speak the names. Something answers with essence." },
            new() { Kind = MissionKind.Reagents, Group = MissionGroup.Dark, Name = "Gather Reagents", Stage = 19, Targets = [SiteKind.Cemetery], MaxTeam = 3, Duration = 120, Skill = Skill.Occult, Difficulty = 2, Heat = 3, Description = "Grave moss and coffin nails hold a little essence." },
            new() { Kind = MissionKind.Curse, Group = MissionGroup.Dark, Name = "Lay a Curse", Awaits = "at the second depth", Stage = 19, Targets = [SiteKind.Church, SiteKind.PoliceStation, SiteKind.TownHall], MaxTeam = 4, Duration = 90, Essence = 8, Skill = Skill.Occult, Difficulty = 4, Description = "Sour the milk of those who speak against you. Police attention falters." },
            new() { Kind = MissionKind.Ambush, Group = MissionGroup.Crime, Name = "Ambush a Patrol", Stage = 20, Targets = [SiteKind.Park, SiteKind.Cemetery, SiteKind.Warehouse, SiteKind.GasStation], MinTeam = 3, MaxTeam = 8, Duration = 20, Skill = Skill.Muscle, Heat = 10, Fight = true, Description = "Draw officers to a quiet place and send them home bruised." },
            new() { Kind = MissionKind.Jailbreak, Group = MissionGroup.Crime, Name = "Jailbreak", Stage = 20, Targets = [SiteKind.PoliceStation], MinTeam = 2, MaxTeam = 5, Duration = 60, Essence = 5, Skill = Skill.Stealth, Difficulty = 5, Heat = 15, Description = "Free every jailed follower without paying a cent." },
            new() { Kind = MissionKind.StormPrecinct, Group = MissionGroup.Crime, Name = "Storm the Precinct", Stage = 21, Targets = [SiteKind.PoliceStation], MinTeam = 8, MaxTeam = 14, Duration = 20, Supplies = 15, Skill = Skill.Muscle, Heat = 20, Fight = true, Leader = Leader.Prophet, Description = "Break the law's back in its own house. Bring your spells." },
            new() { Kind = MissionKind.Blackmail, Group = MissionGroup.Dominion, Name = "Blackmail an Official", Stage = 22, Targets = [SiteKind.TownHall], MaxTeam = 3, Duration = 150, Money = 200, Skill = Skill.Stealth, Difficulty = 4, Heat = 6, Description = "Everyone on the council has something in a drawer." },
            new() { Kind = MissionKind.RaiseBillboard, Group = MissionGroup.Dominion, Name = "Raise a Billboard", Stage = 24, Targets = [SiteKind.Billboard], MaxTeam = 3, Duration = 90, Money = 250, Supplies = 5, Certain = true, Description = "Your sign over the highway wins a little more of the town every day." },
            new() { Kind = MissionKind.Election, Group = MissionGroup.Dominion, Name = "Election Day", Stage = 24, Targets = [SiteKind.TownHall], MinTeam = 3, MaxTeam = 10, Duration = 360, Money = 2000, Difficulty = 4, Description = "Put your own candidate in the mayor's chair. Support and the officials you hold decide it." },
            new() { Kind = MissionKind.Rally, Group = MissionGroup.Dominion, Name = "Great Rally", Stage = 25, Targets = [SiteKind.TownSquare], MinTeam = 5, MaxTeam = 14, Duration = 180, Money = 300, Supplies = 10, Leader = Leader.Prophet, Certain = true, Description = "Banners, bullhorns and the whole town in the square." },
            new() { Kind = MissionKind.FinalRite, Group = MissionGroup.Dominion, Name = "The Final Rite", Awaits = "at the fourth depth", Stage = 26, Targets = [SiteKind.TownSquare], MinTeam = 12, MaxTeam = 30, Duration = 240, Essence = 100, Supplies = 30, Skill = Skill.Occult, Leader = Leader.Prophet, Timing = Timing.Night, Certain = true, Description = "The town kneels. Then the city." },
        ];
        byKind = All.ToDictionary(mission => mission.Kind);
    }

    /// <inheritdoc />
    public IReadOnlyList<MissionDefinition> All { get; }

    /// <inheritdoc />
    public MissionDefinition Get(MissionKind kind)
        => byKind[kind];
}
