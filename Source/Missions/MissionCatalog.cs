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
        SiteKind[] houses = [SiteKind.House1, SiteKind.House2, SiteKind.House3, SiteKind.House4, SiteKind.Apartments, SiteKind.Motel, SiteKind.Trailer, SiteKind.Mansion];
        SiteKind[] businesses = [SiteKind.Laundromat, SiteKind.Diner, SiteKind.Convenience, SiteKind.PrintShop, SiteKind.Hardware, SiteKind.GasStation, SiteKind.PawnShop, SiteKind.AutoShop, SiteKind.Motel, SiteKind.Bar, SiteKind.Nightclub, SiteKind.Cafe, SiteKind.BurgerBar, SiteKind.Cinema, SiteKind.Gym];
        All =
        [
            new() { Kind = MissionKind.Meeting, Group = MissionGroup.Recruiting, Name = "Hold a Meeting", ReputationLevel = 4, AtHome = true, MinTeam = 3, MaxTeam = 4, Duration = 120, Supplies = 2, Leader = Leader.Trusted, Timing = Timing.Evening, Certain = true, Description = "Those you know who trust you most come and trust you more. It takes a leader and two helpers, for twelve guests; a third helper brings two more." },
            new() { Kind = MissionKind.Collection, Group = MissionGroup.Livelihood, Name = "Collection Plate", ReputationLevel = 4, AtHome = true, Duration = 60, Certain = true, Direct = true, Timing = Timing.Evening, Description = "Each follower gives what they can. Once a day." },
            new() { Kind = MissionKind.Vigil, Group = MissionGroup.Recruiting, Name = "Hold a Vigil", ReputationLevel = 5, AtHome = true, MinTeam = 4, MaxTeam = 4, Duration = 120, Funds = 50, Supplies = 3, Leader = Leader.Trusted, Timing = Timing.Evening, Certain = true, Description = "A rite for those who trust you completely, up to six at once. It takes a leader and three helpers to keep the circle." },
            new() { Kind = MissionKind.Bail, Group = MissionGroup.Crime, Name = "Post Bail", ReputationLevel = 6, Targets = [SiteKind.PoliceStation], Duration = 30, Funds = 3750, Certain = true, Direct = true, Description = "Buy back every jailed follower, all of them for one price." },
            new() { Kind = MissionKind.Burglary, Group = MissionGroup.Crime, Name = "Burgle a House", ReputationLevel = 6, Targets = houses, MaxTeam = 3, Duration = 90, Skill = Skill.Stealth, Difficulty = 3, Heat = 10, Description = "Easiest after dark with nobody home. Check who is in." },
            new() { Kind = MissionKind.Racket, Group = MissionGroup.Crime, Name = "Offer Protection", ReputationLevel = 7, Targets = businesses, MaxTeam = 4, Duration = 75, Skill = Skill.Muscle, Difficulty = 3, Heat = 8, Description = "A business that pays every day suffers no unfortunate accidents." },
            new() { Kind = MissionKind.Smuggling, Group = MissionGroup.Crime, Name = "Move Contraband", ReputationLevel = 8, Targets = [SiteKind.Warehouse, SiteKind.GasStation, SiteKind.AutoShop], MinTeam = 2, MaxTeam = 5, Duration = 180, Skill = Skill.Stealth, Difficulty = 4, Heat = 12, Timing = Timing.Night, Description = "Trucks that arrive full and leave empty." },
            new() { Kind = MissionKind.BankJob, Group = MissionGroup.Crime, Name = "Rob the Bank", ReputationLevel = 8, Targets = [SiteKind.Bank], MinTeam = 3, MaxTeam = 6, Duration = 120, Funds = 10000, Skill = Skill.Muscle, Difficulty = 6, Heat = 30, Description = "One great offering. Plan carefully: opened or not, the vault is three days refilling." },
            new() { Kind = MissionKind.StealCodex, Group = MissionGroup.Dark, Name = "Steal the Black Codex", ReputationLevel = 9, Targets = [SiteKind.Library], MinTeam = 2, MaxTeam = 4, Duration = 120, Skill = Skill.Stealth, Difficulty = 4, Heat = 12, Timing = Timing.Night, Description = "Beneath the library, behind a locked grate, the book is waiting." },
            new() { Kind = MissionKind.Offering, Group = MissionGroup.Dark, Name = "The Offering", ReputationLevel = 9, AtHome = true, Duration = 60, Certain = true, Hidden = true, Leader = Leader.Prophet, Timing = Timing.Night, Description = "Something goes down so that something may come up." },
            new() { Kind = MissionKind.MidnightRite, Group = MissionGroup.Dark, Name = "Midnight Rite", Awaits = "after your first offering", ReputationLevel = 9, Targets = [SiteKind.Cemetery], AtHome = true, MinTeam = 3, MaxTeam = 8, Duration = 150, Supplies = 15, Skill = Skill.Occult, Difficulty = 3, Leader = Leader.Trusted, Timing = Timing.Night, Description = $"Speak the names. Something answers with {Icon.Essence.Glyph}." },
            new() { Kind = MissionKind.Curse, Group = MissionGroup.Dark, Name = "Lay a Curse", Awaits = "at the second depth", ReputationLevel = 10, Targets = [SiteKind.Church, SiteKind.PoliceStation, SiteKind.TownHall], MaxTeam = 4, Duration = 90, Essence = 15, Skill = Skill.Occult, Difficulty = 4, Description = $"Sour the milk of those who speak against you. {Icon.Heat.Glyph} falters." },
            new() { Kind = MissionKind.Ambush, Group = MissionGroup.Crime, Name = "Ambush a Patrol", ReputationLevel = 10, Targets = [SiteKind.Park, SiteKind.Cemetery, SiteKind.Warehouse, SiteKind.GasStation], MinTeam = 3, MaxTeam = 8, Duration = 20, Supplies = 20, Skill = Skill.Muscle, Heat = 10, Fight = true, Description = "Draw officers to a quiet place and send them home bruised. Win, and no raid comes for three days." },
            new() { Kind = MissionKind.Jailbreak, Group = MissionGroup.Crime, Name = "Jailbreak", ReputationLevel = 10, Targets = [SiteKind.PoliceStation], MinTeam = 2, MaxTeam = 5, Duration = 60, Essence = 5, Skill = Skill.Stealth, Difficulty = 5, Heat = 15, Description = "Free every jailed follower without paying anything. Those you break out never forget who came for them: bail buys no such devotion." },
            new() { Kind = MissionKind.StormPrecinct, Group = MissionGroup.Crime, Name = "Storm the Precinct", ReputationLevel = 10, Targets = [SiteKind.PoliceStation], MinTeam = 8, MaxTeam = 14, Duration = 20, Supplies = 50, Skill = Skill.Muscle, Heat = 20, Fight = true, Leader = Leader.Prophet, Description = "Break the law's back in its own house. Bring your spells." },
            new() { Kind = MissionKind.Blackmail, Group = MissionGroup.Dominion, Name = "Blackmail an Official", ReputationLevel = 11, Targets = [SiteKind.TownHall], MaxTeam = 3, Duration = 150, Funds = 100000, Skill = Skill.Stealth, Difficulty = 4, Heat = 6, Description = "Everyone on the council has something in a drawer. Each official held helps on Election Day." },
            new() { Kind = MissionKind.RaiseBillboard, Group = MissionGroup.Dominion, Name = "Raise a Billboard", ReputationLevel = 11, Targets = [SiteKind.Billboard], MaxTeam = 3, Duration = 90, Funds = 150000, Supplies = 20, Certain = true, Description = "Your sign over the highway wins a little more of the town every day." },
            new() { Kind = MissionKind.Election, Group = MissionGroup.Dominion, Name = "Election Day", ReputationLevel = 12, Targets = [SiteKind.TownHall], MinTeam = 3, MaxTeam = 10, Duration = 360, Funds = 400000, Difficulty = 4, Description = $"Put your own candidate in the mayor's chair. {Icon.Support.Glyph} decides it, and less than half counts against you. Officials you hold and a charming team help. A mayor of your own drops charges, and {Icon.Heat.Glyph} fades faster." },
            new() { Kind = MissionKind.Rally, Group = MissionGroup.Dominion, Name = "Great Rally", ReputationLevel = 12, Targets = [SiteKind.TownSquare], MinTeam = 5, MaxTeam = 14, Duration = 180, Funds = 150000, Supplies = 30, Leader = Leader.Prophet, Certain = true, Description = "Banners, bullhorns and the whole town in the square." },
            new() { Kind = MissionKind.FinalRite, Group = MissionGroup.Dominion, Name = "The Final Rite", Awaits = "at the fourth depth", ReputationLevel = 12, Targets = [SiteKind.TownSquare], AtHome = true, MinTeam = 12, MaxTeam = 30, Duration = 240, Essence = 100, Supplies = 30, Skill = Skill.Occult, Leader = Leader.Prophet, Timing = Timing.Night, Certain = true, Description = "The town kneels. Then the city." },
        ];
        byKind = All.ToDictionary(mission => mission.Kind);
    }

    /// <inheritdoc />
    public IReadOnlyList<MissionDefinition> All { get; }

    /// <inheritdoc />
    public MissionDefinition Get(MissionKind kind)
        => byKind[kind];
}
