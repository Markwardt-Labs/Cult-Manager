namespace Markwardt.CultManager;

/// <summary>
/// Sets missions going and carries them through.
/// </summary>
internal interface IMissionBoard
{
    /// <summary>
    /// Raised when the missions under way change.
    /// </summary>
    event Action? Changed;

    /// <summary>
    /// Tells why no mission of a kind can be started now, whatever its target.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The reason, or null.</returns>
    string? Refusal(MissionKind kind);

    /// <summary>
    /// Tells why a particular target cannot be chosen.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="site">The target place, or -1.</param>
    /// <returns>The reason, or null.</returns>
    string? TargetRefusal(MissionKind kind, int site);

    /// <summary>
    /// Gets the places a mission can be aimed at now.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The places.</returns>
    IReadOnlyList<Site> Targets(MissionKind kind);

    /// <summary>
    /// Picks the strongest idle team for a mission.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The team, which may be short of the minimum.</returns>
    IReadOnlyList<int> Suggest(MissionKind kind);

    /// <summary>
    /// Picks who would be sent on a one-click order.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The person, or -1 if nobody fitting is free.</returns>
    int Volunteer(MissionKind kind);

    /// <summary>
    /// Tells why a one-click order cannot be given now.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="site">The target place, or -1 to choose the nearest.</param>
    /// <returns>The reason, or null.</returns>
    string? OrderRefusal(MissionKind kind, int site = -1);

    /// <summary>
    /// Gives a one-click order to whoever is best placed.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="site">The target place, or -1 to choose the nearest.</param>
    /// <returns>Why it could not start, or null if it did.</returns>
    string? Order(MissionKind kind, int site = -1);

    /// <summary>
    /// Tells why chosen followers cannot be led to the offering now.
    /// </summary>
    /// <param name="victims">The followers.</param>
    /// <returns>The reason, or null.</returns>
    string? SacrificeRefusal(IReadOnlyList<int> victims);

    /// <summary>
    /// Leads chosen followers to be given to the dark.
    /// </summary>
    /// <param name="victims">The followers.</param>
    /// <returns>Why it could not start, or null if it did.</returns>
    string? Sacrifice(IReadOnlyList<int> victims);

    /// <summary>
    /// Gets how many police would meet a team that goes looking for a fight.
    /// </summary>
    /// <param name="kind">The mission.</param>
    /// <param name="members">How many are going.</param>
    /// <returns>The officers and the riot police.</returns>
    (int Officers, int Riot) Opposition(MissionKind kind, int members);

    /// <summary>
    /// Gets what a mission costs in funds now.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The funds.</returns>
    int Cost(MissionKind kind);

    /// <summary>
    /// Gets how many townsfolk would be invited if a gathering began now.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="members">How many are in the team.</param>
    /// <returns>The number, 0 for missions that invite nobody.</returns>
    int Expected(MissionKind kind, int members);

    /// <summary>
    /// Gets how a planned mission would go if sent out as it last was: the same place and people where they
    /// still can, and others in their stead where they cannot.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The place and team, or null if it was never planned or there is nowhere left for it.</returns>
    Outing? Next(MissionKind kind);

    /// <summary>
    /// Tells why a planned mission cannot be sent out again.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The reason, or null.</returns>
    string? RepeatRefusal(MissionKind kind);

    /// <summary>
    /// Sends out a planned mission as it last was.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Why it could not start, or null if it did.</returns>
    string? Repeat(MissionKind kind);

    /// <summary>
    /// Starts a mission.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="site">The target place, or -1.</param>
    /// <param name="members">The team.</param>
    /// <returns>Why it could not start, or null if it did.</returns>
    string? Launch(MissionKind kind, int site, IReadOnlyList<int> members);

    /// <summary>
    /// Calls a team back, abandoning their mission.
    /// </summary>
    /// <param name="mission">The mission.</param>
    void Recall(Mission mission);

    /// <summary>
    /// Carries missions on.
    /// </summary>
    /// <param name="minutes">Game minutes that passed.</param>
    void Update(double minutes);

    /// <summary>
    /// Gets how far a mission under way has got.
    /// </summary>
    /// <param name="mission">The mission.</param>
    /// <returns>That it is on the way or fighting, or the time left.</returns>
    string Stage(Mission mission);
}

/// <inheritdoc />
internal sealed class MissionBoard : IMissionBoard
{
    private readonly MissionKind[] nightly = [MissionKind.Curse, MissionKind.MidnightRite, MissionKind.Blackmail, MissionKind.RaiseBillboard, MissionKind.Rally];
    private readonly double patience = 480;
    private readonly double rally = 120;
    private readonly float afar = 8f;
    private readonly IGameSession session;
    private readonly IMissionCatalog catalog;
    private readonly IMissionOdds odds;
    private readonly IMissionOutcomes outcomes;
    private readonly ITownLife life;
    private readonly IFlock flock;
    private readonly ICrowds crowds;
    private readonly IBattlefield battlefield;
    private readonly ISignals signals;
    private readonly IDice dice;
    private readonly IRecruiting recruiting;
    private readonly ITimetable timetable;
    private readonly IHoldings holdings;
    private readonly IDarkArts arts;
    private readonly IMissionStaging staging;
    private readonly IMarches marches;
    private readonly INewsFeed news;

    /// <summary>
    /// Initializes a new instance of the <see cref="MissionBoard"/> class.
    /// </summary>
    /// <param name="session">The game.</param>
    /// <param name="catalog">The missions.</param>
    /// <param name="odds">Chances of success.</param>
    /// <param name="outcomes">Results.</param>
    /// <param name="life">Movement.</param>
    /// <param name="flock">Followers.</param>
    /// <param name="crowds">Who is where.</param>
    /// <param name="battlefield">Fights.</param>
    /// <param name="signals">Sights and sounds.</param>
    /// <param name="dice">Chance.</param>
    /// <param name="recruiting">Winning people.</param>
    /// <param name="holdings">What the cult controls.</param>
    /// <param name="arts">The dark magic.</param>
    /// <param name="staging">How teams arrange themselves.</param>
    /// <param name="marches">Teams on the move.</param>
    /// <param name="timetable">When people are free to come.</param>
    /// <param name="news">News.</param>
    public MissionBoard(IGameSession session, IMissionCatalog catalog, IMissionOdds odds, IMissionOutcomes outcomes, ITownLife life, IFlock flock, ICrowds crowds, IBattlefield battlefield, ISignals signals, IDice dice, IRecruiting recruiting, IHoldings holdings, IDarkArts arts, IMissionStaging staging, IMarches marches, ITimetable timetable, INewsFeed news)
    {
        this.session = session;
        this.catalog = catalog;
        this.odds = odds;
        this.outcomes = outcomes;
        this.life = life;
        this.flock = flock;
        this.crowds = crowds;
        this.battlefield = battlefield;
        this.signals = signals;
        this.dice = dice;
        this.recruiting = recruiting;
        this.holdings = holdings;
        this.arts = arts;
        this.staging = staging;
        this.marches = marches;
        this.timetable = timetable;
        this.news = news;
        battlefield.Ended += Fought;
    }

    /// <inheritdoc />
    public event Action? Changed;

    /// <inheritdoc />
    public (int Officers, int Riot) Opposition(MissionKind kind, int members)
        => kind == MissionKind.StormPrecinct ? (8, 3) : (Math.Min(5, 2 + (members / 3)), 0);

    /// <inheritdoc />
    public int Cost(MissionKind kind)
        => catalog.Get(kind).Funds;

    /// <inheritdoc />
    public int Expected(MissionKind kind, int members)
        => Math.Min(Room(kind, members), Invitees(kind).Count());

    /// <inheritdoc />
    public string? Refusal(MissionKind kind)
    {
        MissionDefinition definition = catalog.Get(kind);
        GameState state = session.State;
        CultState cult = state.Cult;
        if (cult.ReputationLevel < definition.ReputationLevel)
        {
            return "Not yet learned.";
        }

        if (kind == MissionKind.FinalRite && cult.ReputationLevel > definition.ReputationLevel)
        {
            return "The town is already yours.";
        }

        if (cult.Funds < Cost(kind))
        {
            return $"Needs {Cost(kind).AsFunds}.";
        }

        if (cult.Supplies < definition.Supplies)
        {
            return $"Needs {definition.Supplies}{Icon.Supplies.Glyph}.";
        }

        if (cult.Essence < definition.Essence)
        {
            return $"Needs {definition.Essence}{Icon.Essence.Glyph}.";
        }

        if (definition.Leader == Leader.Prophet && !flock.Free(state.Prophet))
        {
            return state.Prophet.JailedUntil > state.Minutes ? "The prophet is in jail." : state.Prophet.HurtUntil > state.Minutes ? "The prophet is laid up." : "The prophet is busy.";
        }

        if (definition.Leader == Leader.Trusted && !state.People.Any(person => Trusted(person) && flock.Free(person)))
        {
            return state.Prophet.JailedUntil > state.Minutes ? "You are in jail." : state.Prophet.HurtUntil > state.Minutes ? "You are laid up." : "You are busy.";
        }

        if (state.People.Count(flock.Free) < definition.MinTeam)
        {
            return definition.MinTeam == 1 ? "Nobody is free." : $"Needs {definition.MinTeam} free people.";
        }

        if (definition.Timing == Timing.Evening && state.Clock is >= 2 * 60 and < 17 * 60)
        {
            return "Only from 17:00.";
        }

        if (definition.Timing == Timing.Night && state.Clock is >= 4 * 60 and < 20 * 60)
        {
            return "Only after 20:00.";
        }

        if (definition.Fight && battlefield.Current is not null)
        {
            return "A fight is already raging.";
        }

        if (definition.Fight && state.Missions.Any(mission => catalog.Get(mission.Kind).Fight))
        {
            return "Your people are already on their way to a fight.";
        }

        return kind switch
        {
            MissionKind.Collection when cult.LastCollectionDay == state.Evening => "The plate has gone round today.",
            MissionKind.Collection when !state.Followers.Any(person => person.JailedUntil <= state.Minutes) => "You have nobody to give.",
            MissionKind.Bail or MissionKind.Jailbreak when !state.People.Any(person => (person.IsFollower || person.IsProphet) && person.JailedUntil > state.Minutes) => "Nobody is behind bars.",
            MissionKind.StormPrecinct when holdings.Controls(SiteKind.PoliceStation) => "The precinct already answers to you.",
            MissionKind.StealCodex when cult.Relics.Contains(Relic.BlackCodex) => "The Codex is already yours.",
            MissionKind.MidnightRite when cult.DarkLevel < 1 => "Nothing will answer until you have made an offering.",
            MissionKind.Curse when cult.DarkLevel < 2 => "Needs the second depth of dark magic.",
            MissionKind.FinalRite when cult.DarkLevel < 4 => "Needs the fourth depth of dark magic.",
            MissionKind.Meeting when cult.LastMeetingDay == state.Evening => "You have held a meeting this evening.",
            _ when nightly.Contains(kind) && cult.Evenings.GetValueOrDefault(kind.ToString()) == state.Evening => $"{definition.Name} has been done this evening.",
            MissionKind.Vigil when cult.LastVigilDay == state.Evening => "You have kept a vigil this evening.",
            MissionKind.Vigil when !Invitees(kind).Any() => "Nobody who trusts you completely is rested and able to come.",
            MissionKind.Meeting when !Invitees(kind).Any() => "Nobody you know who still needs persuading is free to come just now.",
            MissionKind.Election when cult.ElectionWon => "Your mayor already sits.",
            MissionKind.BankJob when state.Day < cult.VaultDay => $"The vault is not full again until day {cult.VaultDay}.",
            MissionKind.Ambush when state.Minutes < cult.PatrolsOutAt => $"The patrols keep to the station for {Math.Ceiling((cult.PatrolsOutAt - state.Minutes) / 60)} more hours.",
            MissionKind.Blackmail when state.NextOfficial is null => "Every official is yours.",
            _ => state.Missions.Any(mission => mission.Kind == kind && Single(kind)) ? "Already under way." : null,
        };
    }

    /// <inheritdoc />
    public string? TargetRefusal(MissionKind kind, int site)
    {
        MissionDefinition definition = catalog.Get(kind);
        GameState state = session.State;
        CultState cult = state.Cult;
        if (site < 0 || !Fits(definition, session.Town.Sites[site]))
        {
            return "Not a fitting place.";
        }

        Site place = session.Town.Sites[site];
        if (state.Missions.Any(mission => mission.Kind == kind && mission.Site == site))
        {
            return "Already under way there.";
        }

        return kind switch
        {
            MissionKind.Burglary when place == Home => "That is where you live.",
            MissionKind.Racket when cult.Protected.Contains(site) || state.Controlled.Contains(site) => "They already answer to you.",
            MissionKind.RaiseBillboard when cult.Billboards.Contains(site) => "Already carries your message.",
            _ => null,
        };
    }

    /// <inheritdoc />
    public IReadOnlyList<Site> Targets(MissionKind kind)
        => [.. session.Town.Sites.Where(site => Fits(catalog.Get(kind), site) && TargetRefusal(kind, site.Id) is null)];

    /// <inheritdoc />
    public IReadOnlyList<int> Suggest(MissionKind kind)
    {
        MissionDefinition definition = catalog.Get(kind);
        GameState state = session.State;
        // Large parties where numbers help; otherwise only as many as are needed, plus one for safety.
        int wanted = definition.Fight || definition.Kind is MissionKind.FinalRite or MissionKind.Rally or MissionKind.MidnightRite or MissionKind.Election
            ? definition.MaxTeam
            : Math.Min(definition.MaxTeam, definition.MinTeam + 1);
        List<Person> free = [.. Ranked(definition)];
        List<int> team = [];
        if (definition.Leader == Leader.Trusted && free.FirstOrDefault(Trusted) is Person deputy && !flock.Free(state.Prophet))
        {
            team.Add(deputy.Id);
        }
        else if (flock.Free(state.Prophet) && (definition.Leader != Leader.Anyone || free.Count < definition.MinTeam))
        {
            team.Add(0);
        }

        team.AddRange(free.Select(person => person.Id).Except(team).Take(wanted - team.Count));
        if (team.Count < definition.MinTeam && !team.Contains(0) && flock.Free(state.Prophet))
        {
            team.Add(0);
        }

        return team;
    }

    /// <inheritdoc />
    public int Volunteer(MissionKind kind)
    {
        MissionDefinition definition = catalog.Get(kind);
        GameState state = session.State;
        // Errands go to followers, leaving the prophet free; winning people goes to the prophet first.
        bool errand = definition.Group != MissionGroup.Recruiting;
        return state.People
            .Where(flock.Free)
            .Where(person => definition.Leader switch
            {
                Leader.Prophet => person.IsProphet,
                Leader.Trusted => Trusted(person),
                _ => true,
            })
            .OrderBy(person => person.Doing is not null)
            .ThenBy(person => person.IsProphet == errand)
            .ThenByDescending(person => person.Level(definition.Skill))
            .Select(person => person.Id)
            .DefaultIfEmpty(-1)
            .First();
    }

    /// <inheritdoc />
    public string? OrderRefusal(MissionKind kind, int site = -1)
    {
        if (Refusal(kind) is string refusal)
        {
            return refusal;
        }

        if (Volunteer(kind) < 0)
        {
            return "Nobody is free.";
        }

        return site >= 0 ? TargetRefusal(kind, site) : Targets(kind).Count == 0 ? "There is nowhere to do it." : null;
    }

    /// <inheritdoc />
    public string? Order(MissionKind kind, int site = -1)
    {
        if (OrderRefusal(kind, site) is string refusal)
        {
            return refusal;
        }

        int volunteer = Volunteer(kind);
        if (site < 0)
        {
            Vector2 from = session.State.People[volunteer].Position;
            site = Targets(kind).MinBy(target => target.Entrance.Center.DistanceSquaredTo(from))!.Id;
        }

        return Launch(kind, site, [volunteer]);
    }

    /// <inheritdoc />
    public string Stage(Mission mission)
        => mission.Phase switch
        {
            MissionPhase.Gathering => "on the way",
            MissionPhase.Fighting => "fighting",
            _ => $"{(catalog.Get(mission.Kind).Duration - mission.Elapsed).Spelled} left",
        };

    /// <inheritdoc />
    public string? SacrificeRefusal(IReadOnlyList<int> victims)
        => session.State.Missions.Any(mission => mission.Kind == MissionKind.Offering)
            ? "The offering is under way."
            : arts.Refusal(victims) ?? Refusal(MissionKind.Offering) ?? (victims.All(id => flock.Free(session.State.People[id])) ? null : "Somebody chosen is busy.");

    /// <inheritdoc />
    public string? Sacrifice(IReadOnlyList<int> victims)
    {
        if (SacrificeRefusal(victims) is string refusal)
        {
            return refusal;
        }

        Mission mission = Begin(MissionKind.Offering, Home.Id, [0]);
        mission.Guests = [.. victims];
        Summon(mission);
        signals.Play(Cue.Click);
        Changed?.Invoke();
        return null;
    }

    /// <inheritdoc />
    public Outing? Next(MissionKind kind)
    {
        GameState state = session.State;
        if (!state.Outings.TryGetValue(kind, out Outing? last))
        {
            return null;
        }

        MissionDefinition definition = catalog.Get(kind);
        // What was once held in public for want of a roof comes home.
        int site = last.AtHome || (definition.AtHome && !Home.Type.Outdoor) ? Home.Id : last.Site;
        if (TargetRefusal(kind, site) is not null)
        {
            // The nearest place that will still do.
            Vector2 from = session.Town.Sites[site].Center;
            if (Targets(kind).MinBy(target => target.Center.DistanceSquaredTo(from)) is not Site other)
            {
                return null;
            }

            site = other.Id;
        }

        List<int> team = [.. last.Members.Where(id => flock.Free(state.People[id]))];
        if (definition.Leader == Leader.Trusted && !team.Any(id => Trusted(state.People[id])) && state.People.Where(person => Trusted(person) && flock.Free(person)).OrderBy(person => person.IsProphet).ThenBy(person => person.Doing is not null).FirstOrDefault() is Person leader)
        {
            if (team.Count >= definition.MaxTeam)
            {
                team.RemoveAt(team.Count - 1);
            }

            team.Insert(0, leader.Id);
        }

        int wanted = Math.Max(definition.MinTeam, last.Members.Count);
        team.AddRange(Ranked(definition).Select(person => person.Id).Where(id => !team.Contains(id)).Take(Math.Max(0, wanted - team.Count)));
        // The prophet only steps in when there are too few without them.
        if (team.Count < definition.MinTeam && !team.Contains(0) && flock.Free(state.Prophet))
        {
            team.Add(0);
        }

        return new() { Site = site, Members = team, AtHome = last.AtHome };
    }

    /// <inheritdoc />
    public string? RepeatRefusal(MissionKind kind)
        => Refusal(kind) ?? (Next(kind) is Outing next ? TargetRefusal(kind, next.Site) ?? TeamRefusal(catalog.Get(kind), next.Members) : "There is nowhere to do it.");

    /// <inheritdoc />
    public string? Repeat(MissionKind kind)
        => RepeatRefusal(kind) ?? (Next(kind) is Outing next ? Send(kind, next.Site, next.Members, false) : null);

    /// <inheritdoc />
    public string? Launch(MissionKind kind, int site, IReadOnlyList<int> members)
        => Send(kind, site, members, true);

    private string? Send(MissionKind kind, int site, IReadOnlyList<int> members, bool remember)
    {
        MissionDefinition definition = catalog.Get(kind);
        GameState state = session.State;
        if ((Refusal(kind) ?? TargetRefusal(kind, site)) is string refusal)
        {
            return refusal;
        }

        List<int> team = [.. members.Distinct()];
        if (TeamRefusal(definition, team) is string unfit)
        {
            return unfit;
        }

        CultState cult = state.Cult;
        cult.Funds -= Cost(kind);
        cult.Supplies -= definition.Supplies;
        cult.Essence -= definition.Essence;
        switch (kind)
        {
            case MissionKind.Collection:
                cult.LastCollectionDay = state.Evening;
                break;
            case MissionKind.Meeting:
                cult.LastMeetingDay = state.Evening;
                break;
            case MissionKind.Vigil:
                cult.LastVigilDay = state.Evening;
                break;
            default:
                break;
        }

        if (nightly.Contains(kind))
        {
            cult.Evenings[kind.ToString()] = state.Evening;
        }

        Mission mission = Begin(kind, site, team);
        // Only what was planned by hand is worth remembering; the rest is one click already.
        if (remember && !definition.Direct)
        {
            state.Outings[kind] = new() { Site = site, Members = [.. team], AtHome = definition.AtHome && site == Home.Id };
        }

        if (kind is MissionKind.Meeting or MissionKind.Rally or MissionKind.Vigil)
        {
            Invite(mission);
        }

        signals.Play(Cue.Click);
        Changed?.Invoke();
        return null;
    }

    // Idle ones first, and of those whoever has the very job a mission leans on, then the ablest.
    private IEnumerable<Person> Ranked(MissionDefinition definition)
        => session.State.Followers.Where(flock.Free).OrderByDescending(person => person.Doing is null)
            .ThenByDescending(person => (definition.Kind == MissionKind.BankJob && person.Role == Role.Banker) || (definition.Kind == MissionKind.StealCodex && person.Role == Role.Librarian))
            .ThenByDescending(person => person.Level(definition.Skill))
            .ThenByDescending(person => person.Loyalty);

    private string? TeamRefusal(MissionDefinition definition, IReadOnlyList<int> team)
    {
        GameState state = session.State;
        return team.Count < definition.MinTeam ? $"Needs at least {definition.MinTeam}."
            : team.Count > definition.MaxTeam ? $"No more than {definition.MaxTeam}."
            : definition.Leader == Leader.Prophet && !team.Contains(0) ? "The prophet must lead this."
            : definition.Leader == Leader.Trusted && !team.Any(id => Trusted(state.People[id])) ? state.Followers.Any(person => person.Rank >= Rank.Acolyte) ? "You or an Acolyte must lead this." : "You must lead this."
            : team.All(id => flock.Free(state.People[id])) ? null : "Somebody in the team is busy.";
    }

    /// <inheritdoc />
    public void Recall(Mission mission)
    {
        if (mission.Phase == MissionPhase.Fighting)
        {
            return;
        }

        Abandon(mission);
    }

    /// <inheritdoc />
    public void Update(double minutes)
    {
        marches.Update(minutes);
        foreach (Mission mission in session.State.Missions.ToList())
        {
            Advance(mission, minutes);
        }
    }

    private void Advance(Mission mission, double minutes)
    {
        GameState state = session.State;
        MissionDefinition definition = catalog.Get(mission.Kind);
        if (mission.Phase == MissionPhase.Fighting)
        {
            return;
        }

        // Whoever was arrested or laid up on the way, or has left the cult, drops out.
        foreach (int id in mission.Members.Where(id => state.People[id] is { IsFollower: false, IsProphet: false } || state.People[id].JailedUntil > state.Minutes || state.People[id].HurtUntil > state.Minutes).ToList())
        {
            Robe(state.People[id], false);
            state.People[id].Mission = 0;
            state.People[id].Goal = -1;
            mission.Members.Remove(id);
        }

        // Nor is a guest struck down on the way brought along from their sickbed.
        foreach (int id in mission.Guests.Where(id => state.People[id].HurtUntil > state.Minutes).ToList())
        {
            state.People[id].Mission = 0;
            state.People[id].Goal = -1;
            mission.Guests.Remove(id);
        }

        if (mission.Members.Count == 0)
        {
            Abandon(mission, "Nobody is left to carry it out.");
            return;
        }

        // Nobody is given up who has already walked away.
        if (mission.Kind == MissionKind.Offering && mission.Guests.Any(id => !state.People[id].IsFollower))
        {
            Abandon(mission, "Somebody to be given has walked away.");
            return;
        }

        mission.Elapsed += minutes;
        if (mission.Phase == MissionPhase.Gathering)
        {
            Gather(mission, definition);
            return;
        }

        // Anybody still on the way when a save was loaded must be sent again.
        IReadOnlyDictionary<int, Station> parts = staging.Arrange(mission);
        foreach (Person member in mission.Members.Select(id => state.People[id]).Where(member => !member.Led && member.Goal != mission.Site))
        {
            life.Send(member, mission.Site, parts[member.Id].Place, Activity.Mission);
        }

        Escort(mission, parts);
        Settle(mission, parts, true);
        Perform(mission, definition, minutes);
        if (mission.Elapsed < definition.Duration)
        {
            return;
        }

        Finish(mission, dice.Chance(odds.Estimate(definition, mission.Site, mission.Members).Percent / 100.0));
    }

    private void Gather(Mission mission, MissionDefinition definition)
    {
        GameState state = session.State;
        List<Person> team = [.. mission.Members.Select(id => state.People[id])];
        IReadOnlyDictionary<int, Station> parts = staging.Arrange(mission);
        if (marches.Underway(mission.Id) || !Muster(mission, team, parts))
        {
            // Stragglers make their own way, and anyone who set out before a save was loaded must be sent again.
            foreach (Person member in team.Where(member => !member.Led && member.Goal != mission.Site))
            {
                life.Send(member, mission.Site, parts[member.Id].Place, Activity.Mission);
            }
        }

        Escort(mission, parts);
        Settle(mission, parts, false);

        // A rally starts without the stragglers; anything held at home waits for those expected.
        bool ready = team.All(member => !member.IsMoving && member.At == mission.Site)
            && (mission.Kind == MissionKind.Rally || mission.Guests.All(id => !state.People[id].IsMoving && state.People[id].At == mission.Site));

        if (!ready && mission.Elapsed < patience)
        {
            return;
        }

        // After waiting long enough, whatever the team can do without the late arrivals goes ahead.
        if (!ready && !team.All(member => member.At == mission.Site))
        {
            Abandon(mission, "Not everybody could get there.");
            return;
        }

        // A raid may have started while they were on the way; they wait for it to end.
        if (definition.Fight && battlefield.Current is not null)
        {
            return;
        }

        marches.End(mission.Id);
        mission.Elapsed = 0;
        mission.Phase = definition.Fight ? MissionPhase.Fighting : MissionPhase.Working;
        if (definition.Fight)
        {
            (int officers, int riot) = Opposition(mission.Kind, mission.Members.Count);
            battlefield.Start(mission.Id, mission.Site, mission.Members, officers, riot);
        }

        Changed?.Invoke();
    }

    // A team bound for somewhere far off first comes together and then goes as one. True while that is so.
    private bool Muster(Mission mission, List<Person> team, IReadOnlyDictionary<int, Station> parts)
    {
        Person leader = staging.Leader(mission);
        Vector2 destination = parts[leader.Id].Place.Position;
        if (team.Count < 2 || leader.Goal == mission.Site || leader.Position.DistanceTo(destination) <= afar)
        {
            return false;
        }

        if (leader.IsMoving || leader.At >= 0 || leader.Goal >= 0)
        {
            leader.Path.Clear();
            leader.At = -1;
            leader.Goal = -1;
        }

        leader.Activity = Activity.Mission;
        List<Person> column = [leader, .. team.Where(member => member != leader)];
        List<Place> places = marches.Muster(leader.Position, destination, column.Count);
        List<Person> present = [leader];
        for (int i = 1; i < column.Count; i++)
        {
            Person member = column[i];
            if (!member.IsMoving && member.Position.DistanceTo(places[i].Position) <= 0.2f)
            {
                member.Facing = places[i].Facing;
                member.At = -1;
                member.Goal = -1;
                present.Add(member);
            }
            else if (member.Path.Count == 0 || member.Path.Last().DistanceTo(places[i].Position) > 0.2f)
            {
                life.Send(member, places[i].Position, Activity.Mission);
            }
        }

        leader.Facing = places[0].Facing;
        // Stragglers are left to make their own way.
        if (present.Count == column.Count || mission.Elapsed >= rally)
        {
            marches.Begin(mission.Id, present, destination, mission.Site);
        }

        return true;
    }

    // Whoever has arrived takes their part; once the work has begun, those out of their places move to them.
    private void Settle(Mission mission, IReadOnlyDictionary<int, Station> parts, bool working)
    {
        foreach ((int id, Station part) in parts)
        {
            Person person = session.State.People[id];
            if (person.Mission != mission.Id || person.Goal != mission.Site)
            {
                continue;
            }

            person.Outside = part.Outside;
            if (person.IsMoving || person.At != mission.Site)
            {
                continue;
            }

            bool shown = part.Outside || session.Town.Sites[mission.Site].Type.Outdoor;
            if (shown && person.Position.DistanceTo(part.Place.Position) > 0.3f)
            {
                if (working)
                {
                    life.Send(person, mission.Site, part.Place, person.Activity);
                }

                continue;
            }

            if (shown)
            {
                person.Facing = part.Place.Facing;
            }

            person.Pose = working ? part.Pose : Pose.None;
        }
    }

    private void Perform(Mission mission, MissionDefinition definition, double minutes)
    {
        // Now and then somebody at work shows what they are about.
        if (!dice.Chance(minutes / 4))
        {
            return;
        }

        // Those who came to a gathering show how they take it as often as the team shows what it is doing.
        if (mission.Guests.Count > 0 && mission.Kind is MissionKind.Meeting or MissionKind.Rally && dice.Chance(0.5))
        {
            Person guest = session.State.People[mission.Guests[dice.Range(0, mission.Guests.Count - 1)]];
            signals.Show(guest, guest.Susceptibility < 0.7 ? Bubble.Question : guest.Susceptibility >= 1 ? Bubble.Heart : Bubble.Exclaim);
            return;
        }

        Person member = session.State.People[mission.Members[dice.Range(0, mission.Members.Count - 1)]];
        signals.Show(member, mission.Kind switch
        {
            MissionKind.Collection => Bubble.Funds,
            MissionKind.Meeting => Bubble.Speech,
            MissionKind.Rally => Bubble.Exclaim,
            _ => Bubble.Eye,
        });
        if (mission.Kind is MissionKind.MidnightRite or MissionKind.FinalRite && crowds.Visible(member))
        {
            signals.Show(EffectKind.Whisper, member.Position);
        }
    }

    private void Escort(Mission mission, IReadOnlyDictionary<int, Station> parts)
    {
        foreach (Person guest in mission.Guests.Select(id => session.State.People[id]).Where(guest => guest.Mission == mission.Id && guest.Goal != mission.Site))
        {
            life.Send(guest, mission.Site, parts[guest.Id].Place, Activity.Gathering);
        }
    }

    private void Invite(Mission mission)
    {
        IEnumerable<Person> open = Invitees(mission.Kind);
        mission.Guests =
        [
            .. (mission.Kind switch
            {
                MissionKind.Vigil => open.OrderByDescending(person => person.Brainwash),
                MissionKind.Meeting => open.OrderByDescending(person => person.Confidence),
                _ => open.OrderByDescending(person => person.Opinion + person.Confidence),
            }).Take(Room(mission.Kind, mission.Members.Count)).Select(person => person.Id),
        ];
        Summon(mission);
    }

    private int Room(MissionKind kind, int members)
        => kind switch
        {
            MissionKind.Vigil => 6,
            MissionKind.Meeting => 6 + (members * 2),
            MissionKind.Rally => 40,
            _ => 0,
        };

    // Anybody already on their way to be met is left alone, or they would be pulled two ways.
    private IEnumerable<Person> Invitees(MissionKind kind)
    {
        GameState state = session.State;
        IEnumerable<Person> open = state.People.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone && person.Mission == 0
            && person.Activity is not (Activity.Sleeping or Activity.Jailed or Activity.Recovering) && !person.Attending && recruiting.Reluctance(person) is null
            && timetable.Occupied(person, state.Minutes) is null);
        return kind switch
        {
            MissionKind.Vigil => open.Where(person => person.Confidence >= recruiting.Trust && person.NextRitual <= state.Minutes),
            MissionKind.Meeting => open.Where(person => person.Known && person.Confidence < 100),
            _ => open,
        };
    }

    private void Summon(Mission mission)
    {
        foreach (Person guest in mission.Guests.Select(id => session.State.People[id]))
        {
            guest.Mission = mission.Id;
            guest.Engaged = false;
            guest.Activity = Activity.Gathering;
            guest.Goal = -1;
        }

        Escort(mission, staging.Arrange(mission));
    }

    private Mission Begin(MissionKind kind, int site, List<int> team)
    {
        GameState state = session.State;
        Mission mission = new() { Id = state.NextMission++, Kind = kind, Site = site, Members = team };
        state.Missions.Add(mission);
        foreach (int id in team)
        {
            Person member = state.People[id];
            member.Mission = mission.Id;
            Robe(member, true);
            member.Activity = Activity.Mission;
            // Whoever is not yet on the way is sent, or gathered to march, at the next step of the game.
            member.Goal = -1;
            member.At = member.IsMoving ? -1 : member.At;
        }

        return mission;
    }

    private Site Home => session.Town.Base(session.State.Cult.SanctumLevel);

    private bool Fits(MissionDefinition definition, Site site)
        => definition.Fits(site, Home);

    private bool Trusted(Person person)
        => person.IsProphet || person.Rank >= Rank.Acolyte;

    private bool Single(MissionKind kind)
        => kind is MissionKind.BankJob or MissionKind.Meeting or MissionKind.Vigil or MissionKind.Collection or MissionKind.Election or MissionKind.StealCodex or MissionKind.Offering or MissionKind.FinalRite or MissionKind.Bail or MissionKind.Jailbreak;

    private void Fought(Skirmish skirmish, bool won)
    {
        if (session.State.Missions.FirstOrDefault(mission => mission.Id == skirmish.Mission) is Mission mission)
        {
            Finish(mission, won);
        }
    }

    private void Finish(Mission mission, bool success)
    {
        outcomes.Apply(mission, success);
        Release(mission);
        signals.Complete();
        Changed?.Invoke();
    }

    // A reason is given for what the player did not call off themselves, who would otherwise only find it gone.
    private void Abandon(Mission mission, string? reason = null)
    {
        if (reason is not null)
        {
            news.Post($"{catalog.Get(mission.Kind).Name} is given up. {reason}", Tone.Bad, site: mission.Site);
            signals.Complete();
        }

        // A plate nobody passed has not gone round, nor was a gathering held that never began.
        switch (mission.Phase == MissionPhase.Gathering ? mission.Kind : (MissionKind?)null)
        {
            case MissionKind.Collection:
                session.State.Cult.LastCollectionDay = 0;
                break;
            case MissionKind.Meeting:
                session.State.Cult.LastMeetingDay = 0;
                break;
            case MissionKind.Vigil:
                session.State.Cult.LastVigilDay = 0;
                break;
            default:
                break;
        }

        Release(mission);
        Changed?.Invoke();
    }

    private void Release(Mission mission)
    {
        GameState state = session.State;
        marches.End(mission.Id);
        foreach (Person person in mission.Members.Concat(mission.Guests).Select(id => state.People[id]).Where(person => person.Mission == mission.Id))
        {
            person.Mission = 0;
            person.Activity = Activity.Waiting;
            Robe(person, false);
            // Townsfolk pick their day back up; the prophet stays where they were left, and duties find their own way.
            if (!person.IsProphet)
            {
                person.Goal = person.At >= 0 && !person.IsMoving ? person.At : -1;
            }
        }

        state.Missions.Remove(mission);
    }

    private void Robe(Person person, bool on)
    {
        // Once the faithful know the dark arts they go about cult business in robes.
        if (person.IsProphet || !person.IsFollower || !session.State.Cult.Relics.Contains(Relic.BlackCodex))
        {
            return;
        }

        if (on)
        {
            if (person.Look is not (19 or 20))
            {
                person.Plain = person.Look;
            }

            person.Look = 19;
        }
        else if (person.Look == 19)
        {
            person.Look = 20;
        }
    }
}
