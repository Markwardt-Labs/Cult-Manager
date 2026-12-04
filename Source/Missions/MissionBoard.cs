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
    /// Gets how many townsfolk are ready for a rite, or 0 while none can be held.
    /// </summary>
    int RitesWaiting { get; }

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
    /// <param name="person">The target person, or -1.</param>
    /// <returns>The reason, or null.</returns>
    string? TargetRefusal(MissionKind kind, int site, int person);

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
    /// <param name="person">The target person, or -1.</param>
    /// <returns>The reason, or null.</returns>
    string? OrderRefusal(MissionKind kind, int site = -1, int person = -1);

    /// <summary>
    /// Gives a one-click order to whoever is best placed.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="site">The target place, or -1 to choose the nearest.</param>
    /// <param name="person">The target person, or -1.</param>
    /// <returns>Why it could not start, or null if it did.</returns>
    string? Order(MissionKind kind, int site = -1, int person = -1);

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
    /// Gets what a mission costs in money now.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The money.</returns>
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
    /// <param name="person">The target person, or -1.</param>
    /// <param name="members">The team.</param>
    /// <param name="standing">Whether it is a standing duty, taken up without an order.</param>
    /// <returns>Why it could not start, or null if it did.</returns>
    string? Launch(MissionKind kind, int site, int person, IReadOnlyList<int> members, bool standing = false);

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
}

/// <inheritdoc />
internal sealed class MissionBoard : IMissionBoard
{
    private readonly double patience = 480;
    private readonly double breather = 120;
    private readonly double calledBack = 180;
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
    private readonly IHoldings holdings;
    private readonly IDarkArts arts;
    private readonly INeeds needs;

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
    /// <param name="needs">What people lack.</param>
    public MissionBoard(IGameSession session, IMissionCatalog catalog, IMissionOdds odds, IMissionOutcomes outcomes, ITownLife life, IFlock flock, ICrowds crowds, IBattlefield battlefield, ISignals signals, IDice dice, IRecruiting recruiting, IHoldings holdings, IDarkArts arts, INeeds needs)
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
        this.needs = needs;
        battlefield.Ended += Fought;
    }

    /// <inheritdoc />
    public event Action? Changed;

    /// <inheritdoc />
    public int RitesWaiting
        => Refusal(MissionKind.Ritual) is null && Volunteer(MissionKind.Ritual) >= 0
            ? session.State.People.Count(person => person.Known && !person.IsFollower && TargetRefusal(MissionKind.Ritual, -1, person.Id) is null)
            : 0;

    /// <inheritdoc />
    public int Cost(MissionKind kind)
        => kind is MissionKind.GiftCoffee or MissionKind.GiftMeal && holdings.Controls(SiteKind.Diner) ? 0 : catalog.Get(kind).Money;

    /// <inheritdoc />
    public int Expected(MissionKind kind, int members)
        => Math.Min(Room(kind, members), Invitees(kind).Count());

    /// <inheritdoc />
    public string? Refusal(MissionKind kind)
    {
        MissionDefinition definition = catalog.Get(kind);
        GameState state = session.State;
        CultState cult = state.Cult;
        if (cult.Stage < definition.Stage)
        {
            return "Not yet learned.";
        }

        if (cult.Money < Cost(kind))
        {
            return $"Needs ${Cost(kind)}.";
        }

        if (cult.Supplies < definition.Supplies)
        {
            return $"Needs {definition.Supplies} supplies.";
        }

        if (cult.Pamphlets < definition.Pamphlets)
        {
            return $"Needs {definition.Pamphlets} pamphlets.";
        }

        if (cult.Essence < definition.Essence)
        {
            return $"Needs {definition.Essence} essence.";
        }

        if (definition.Leader == Leader.Prophet && !flock.Free(state.Prophet))
        {
            return "The prophet is busy.";
        }

        if (definition.Leader == Leader.Trusted && !state.People.Any(person => Trusted(person) && flock.Free(person)))
        {
            return "You are busy.";
        }

        if (state.People.Count(flock.Free) < definition.MinTeam)
        {
            return definition.MinTeam == 1 ? "Nobody is free." : $"Needs {definition.MinTeam} free people.";
        }

        if (definition.Timing == Timing.Evening && state.Clock is >= 2 * 60 and < 17 * 60)
        {
            return "Only from 5 in the evening.";
        }

        if (definition.Timing == Timing.Night && state.Clock is >= 4 * 60 and < 20 * 60)
        {
            return "Only after 8 at night.";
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
            MissionKind.StealCodex when cult.Relics.Contains(Relic.BlackCodex) => "The Codex is already yours.",
            MissionKind.MidnightRite when cult.DarkLevel < 1 => "Nothing will answer until you have made an offering.",
            MissionKind.Curse when cult.DarkLevel < 2 => "Needs the second depth of dark magic.",
            MissionKind.FinalRite when cult.DarkLevel < 4 => "Needs the fourth depth of dark magic.",
            MissionKind.Meeting when cult.LastMeetingDay == state.Evening => "You have held a meeting this evening.",
            MissionKind.Vigil when cult.LastVigilDay == state.Evening => "You have kept a vigil this evening.",
            MissionKind.Vigil when !Invitees(kind).Any() => "Nobody who trusts you enough is rested and able to come.",
            MissionKind.Meeting when !Invitees(kind).Any() => "Nobody you know can come. Meet more people.",
            MissionKind.Election when cult.ElectionWon => "Your mayor already sits.",
            MissionKind.Blackmail when state.OfficialsHeld >= state.People.Count(person => person.Role is Role.Mayor or Role.Councillor) => "Every official is yours.",
            _ => state.Missions.Any(mission => mission.Kind == kind && Single(kind)) ? "Already under way." : null,
        };
    }

    /// <inheritdoc />
    public string? TargetRefusal(MissionKind kind, int site, int person)
    {
        MissionDefinition definition = catalog.Get(kind);
        if (definition.ForPerson)
        {
            return PersonRefusal(kind, person);
        }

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
            MissionKind.Print when place.Kind != SiteKind.PrintShop && !cult.Upgrades.Contains(Upgrade.PrintingPress) => "Your home has no press.",
            MissionKind.Racket when cult.Protected.Contains(site) || state.Controlled.Contains(site) => "They already answer to you.",
            MissionKind.RaiseBillboard when cult.Billboards.Contains(site) => "Already carries your message.",
            _ => null,
        };
    }

    /// <inheritdoc />
    public IReadOnlyList<Site> Targets(MissionKind kind)
        => [.. session.Town.Sites.Where(site => Fits(catalog.Get(kind), site) && TargetRefusal(kind, site.Id, -1) is null)];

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
        // Errands go to followers, leaving the prophet free to win people; winning people goes to them first.
        // Printing is filed under recruiting, but anyone can mind a press.
        bool errand = definition.Group != MissionGroup.Recruiting || kind == MissionKind.Print;
        return state.People
            .Where(flock.Free)
            .Where(person => definition.Leader switch
            {
                Leader.Prophet => person.IsProphet,
                Leader.Trusted => Trusted(person),
                _ => true,
            })
            .OrderBy(person => person.IsProphet == errand)
            .ThenBy(person => person.Duty is not null)
            .ThenByDescending(person => person.Level(definition.Skill))
            .Select(person => person.Id)
            .DefaultIfEmpty(-1)
            .First();
    }

    /// <inheritdoc />
    public string? OrderRefusal(MissionKind kind, int site = -1, int person = -1)
    {
        if (Refusal(kind) is string refusal)
        {
            return refusal;
        }

        int volunteer = Volunteer(kind);
        if (volunteer < 0)
        {
            return "Nobody is free.";
        }

        MissionDefinition definition = catalog.Get(kind);
        if (definition.ForPerson)
        {
            return PersonRefusal(kind, person);
        }

        return site >= 0 ? TargetRefusal(kind, site, -1) : Targets(kind).Count == 0 ? "There is nowhere to do it." : null;
    }

    /// <inheritdoc />
    public string? Order(MissionKind kind, int site = -1, int person = -1)
    {
        if (OrderRefusal(kind, site, person) is string refusal)
        {
            return refusal;
        }

        int volunteer = Volunteer(kind);
        MissionDefinition definition = catalog.Get(kind);
        if (!definition.ForPerson && site < 0)
        {
            Vector2 from = session.State.People[volunteer].Position;
            site = Targets(kind).MinBy(target => target.Entrance.Center.DistanceSquaredTo(from))!.Id;
        }

        return Launch(kind, site, person, [volunteer]);
    }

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

        Mission mission = Begin(MissionKind.Offering, Home.Id, -1, [0]);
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
        int site = last.AtHome ? Home.Id : last.Site;
        if (TargetRefusal(kind, site, -1) is not null)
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
        if (definition.Leader == Leader.Trusted && !team.Any(id => Trusted(state.People[id])) && state.People.FirstOrDefault(person => Trusted(person) && flock.Free(person)) is Person leader)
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
        => Refusal(kind) ?? (Next(kind) is Outing next ? TargetRefusal(kind, next.Site, -1) ?? TeamRefusal(catalog.Get(kind), next.Members) : "There is nowhere to do it.");

    /// <inheritdoc />
    public string? Repeat(MissionKind kind)
        => RepeatRefusal(kind) ?? (Next(kind) is Outing next ? Send(kind, next.Site, -1, next.Members, false, false) : null);

    /// <inheritdoc />
    public string? Launch(MissionKind kind, int site, int person, IReadOnlyList<int> members, bool standing = false)
        => Send(kind, site, person, members, standing, !standing);

    private string? Send(MissionKind kind, int site, int person, IReadOnlyList<int> members, bool standing, bool remember)
    {
        MissionDefinition definition = catalog.Get(kind);
        GameState state = session.State;
        if (definition.Visits)
        {
            site = Home.Id;
        }

        if ((Refusal(kind) ?? TargetRefusal(kind, site, person)) is string refusal)
        {
            return refusal;
        }

        List<int> team = [.. members.Distinct()];
        if (TeamRefusal(definition, team) is string unfit)
        {
            return unfit;
        }

        CultState cult = state.Cult;
        cult.Money -= Cost(kind);
        cult.Supplies -= definition.Supplies;
        cult.Pamphlets -= definition.Pamphlets;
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

        Mission mission = Begin(kind, definition.AtPerson ? -1 : site, definition.ForPerson ? person : -1, team);
        mission.Standing = standing;
        // Only what was planned by hand is worth remembering; the rest is one click already.
        if (remember && !definition.Direct && !definition.ForPerson)
        {
            state.Outings[kind] = new() { Site = site, Members = [.. team], AtHome = definition.AtHome && site == Home.Id };
        }

        if (definition.Visits)
        {
            mission.Guests = [person];
            Summon(mission);
        }
        else if (kind is MissionKind.Meeting or MissionKind.Rally or MissionKind.Vigil)
        {
            Invite(mission);
        }

        if (!standing)
        {
            signals.Play(Cue.Click);
        }

        Changed?.Invoke();
        return null;
    }

    private IEnumerable<Person> Ranked(MissionDefinition definition)
        => session.State.Followers.Where(flock.Free).OrderByDescending(person => person.Level(definition.Skill)).ThenByDescending(person => person.Loyalty);

    private string? TeamRefusal(MissionDefinition definition, IReadOnlyList<int> team)
    {
        GameState state = session.State;
        return team.Count < definition.MinTeam ? $"Needs at least {definition.MinTeam}."
            : team.Count > definition.MaxTeam ? $"No more than {definition.MaxTeam}."
            : definition.Leader == Leader.Prophet && !team.Contains(0) ? "The prophet must lead this."
            : definition.Leader == Leader.Trusted && !team.Any(id => Trusted(state.People[id])) ? "You or an Acolyte must lead this."
            : team.All(id => flock.Free(state.People[id])) ? null : "Somebody in the team is busy.";
    }

    /// <inheritdoc />
    public void Recall(Mission mission)
    {
        if (mission.Phase == MissionPhase.Fighting)
        {
            return;
        }

        // Somebody called back from a duty stays within reach for a while.
        Rest(mission, calledBack);
        Abandon(mission);
    }

    /// <inheritdoc />
    public void Update(double minutes)
    {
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
            state.People[id].Mission = 0;
            state.People[id].Goal = -1;
            mission.Members.Remove(id);
        }

        // Nobody is given up who has already walked away.
        if (mission.Members.Count == 0 || (definition.AtPerson && state.People[mission.Target].IsFollower)
            || (mission.Kind == MissionKind.Offering && mission.Guests.Any(id => !state.People[id].IsFollower)))
        {
            Abandon(mission);
            return;
        }

        mission.Elapsed += minutes;
        if (mission.Phase == MissionPhase.Gathering)
        {
            Gather(mission, definition);
            return;
        }

        // Guests still on the way when a save was loaded must be sent again.
        Escort(mission);
        Perform(mission, definition, minutes);
        if (mission.Elapsed < definition.Duration)
        {
            return;
        }

        Finish(mission, dice.Chance(odds.Estimate(definition, mission.Site, mission.Target, mission.Members).Percent / 100.0));
    }

    private void Gather(Mission mission, MissionDefinition definition)
    {
        GameState state = session.State;
        List<Person> team = [.. mission.Members.Select(id => state.People[id])];
        bool ready;
        if (definition.AtPerson)
        {
            Person target = state.People[mission.Target];
            ready = team.All(member => (member.At >= 0 && member.At == target.At) || member.Position.DistanceTo(target.Position) <= 2.5f);
            // Somebody who has wandered well away from where a member is heading is headed for afresh.
            foreach (Person member in team.Where(member => !ready && (!member.IsMoving || member.Path.Last().Center.DistanceTo(target.Position) > 3f)))
            {
                Approach(member, target);
            }

            if (ready)
            {
                target.Mission = mission.Id;
                target.Path.Clear();
                signals.Show(target, Bubble.Question);
            }
        }
        else
        {
            // Anyone who set out before a save was loaded must be sent again.
            foreach (Person member in team.Where(member => member.Goal != mission.Site))
            {
                life.Send(member, mission.Site, Activity.Mission);
            }

            Escort(mission);

            // A rally starts without the stragglers; anything held at home waits for those expected.
            ready = team.All(member => !member.IsMoving && member.At == mission.Site)
                && (mission.Kind == MissionKind.Rally || mission.Guests.All(id => !state.People[id].IsMoving && state.People[id].At == mission.Site));
        }

        if (!ready && mission.Elapsed < patience)
        {
            return;
        }

        // After waiting long enough, whatever the team can do without the late arrivals goes ahead.
        if (!ready && (definition.ForPerson || !team.All(member => member.At == mission.Site)))
        {
            Abandon(mission);
            return;
        }

        // A raid may have started while they were on the way; they wait for it to end.
        if (definition.Fight && battlefield.Current is not null)
        {
            return;
        }

        mission.Elapsed = 0;
        mission.Phase = definition.Fight ? MissionPhase.Fighting : MissionPhase.Working;
        if (definition.Fight)
        {
            (int officers, int riot) = mission.Kind == MissionKind.StormPrecinct ? (8, 3) : (Math.Min(5, 2 + (mission.Members.Count / 3)), 0);
            battlefield.Start(mission.Id, mission.Site, mission.Members, officers, riot);
        }

        Changed?.Invoke();
    }

    private void Perform(Mission mission, MissionDefinition definition, double minutes)
    {
        // Now and then somebody at work shows what they are about.
        if (!dice.Chance(minutes / 4))
        {
            return;
        }

        Person member = session.State.People[mission.Members[dice.Range(0, mission.Members.Count - 1)]];
        if (!crowds.Visible(member))
        {
            return;
        }

        signals.Show(member, mission.Kind switch
        {
            MissionKind.Pamphlets => Bubble.Pamphlet,
            MissionKind.Beg or MissionKind.BakeSale or MissionKind.OddJobs => Bubble.Money,
            MissionKind.Sermon or MissionKind.Rally or MissionKind.Talk or MissionKind.Chat => Bubble.Exclaim,
            MissionKind.GiftCoffee or MissionKind.GiftMeal or MissionKind.GiftPresent or MissionKind.GiftLavish => Bubble.Heart,
            _ => Bubble.Eye,
        });
        if (mission.Kind is MissionKind.MidnightRite or MissionKind.FinalRite)
        {
            signals.Show(EffectKind.Whisper, member.Position);
        }
    }

    private void Escort(Mission mission)
    {
        foreach (Person guest in mission.Guests.Select(id => session.State.People[id]).Where(guest => guest.Mission == mission.Id && guest.Goal != mission.Site))
        {
            life.Send(guest, mission.Site, Activity.Gathering);
        }
    }

    private void Approach(Person member, Person target)
    {
        if (target.At >= 0 && !target.IsMoving && !session.Town.Sites[target.At].Type.Outdoor)
        {
            life.Send(member, target.At, Activity.Mission);
        }
        else
        {
            life.Send(member, GridCell.At(target.Position), Activity.Mission);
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
            && person.Activity is not (Activity.Sleeping or Activity.Jailed or Activity.Recovering) && recruiting.Reluctance(person) is null
            && !state.Missions.Any(mission => mission.Target == person.Id));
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
            life.Send(guest, mission.Site, Activity.Gathering);
        }
    }

    private Mission Begin(MissionKind kind, int site, int person, List<int> team)
    {
        MissionDefinition definition = catalog.Get(kind);
        GameState state = session.State;
        Mission mission = new() { Id = state.NextMission++, Kind = kind, Site = site, Target = person, Members = team };
        state.Missions.Add(mission);
        foreach (int id in team)
        {
            Person member = state.People[id];
            member.Mission = mission.Id;
            Robe(member, true);
            if (definition.AtPerson)
            {
                Approach(member, state.People[person]);
            }
            else
            {
                life.Send(member, site, Activity.Mission);
            }
        }

        return mission;
    }

    private string? PersonRefusal(MissionKind kind, int person)
    {
        if (person < 0)
        {
            return "Click a person in town.";
        }

        GameState state = session.State;
        Person target = state.People[person];
        if (target.IsProphet || target.IsFollower)
        {
            return "Already yours.";
        }

        if (target.Gone || target.JailedUntil > state.Minutes || target.Mission != 0 || state.Missions.Any(mission => mission.Target == person))
        {
            return "They are occupied just now.";
        }

        if (kind == MissionKind.Talk)
        {
            return target.Known ? "You know them already." : null;
        }

        if (!target.Known)
        {
            return "Talk to them first.";
        }

        string? reluctance = recruiting.Reluctance(target);
        if (kind == MissionKind.Ritual)
        {
            if (reluctance is not null)
            {
                return reluctance;
            }

            if (target.Confidence < recruiting.Trust)
            {
                return $"They must trust you more ({(int)target.Confidence} of {recruiting.Trust}).";
            }

            if (flock.Count >= flock.Capacity)
            {
                return "No room for another. Find a bigger home, or cast somebody out.";
            }

            return target.NextRitual > state.Minutes ? Wait(target.NextRitual) : null;
        }

        if (reluctance is not null && target.Confidence >= 30)
        {
            return reluctance;
        }

        if (kind == MissionKind.Chat)
        {
            return target.Confidence >= needs.Chatter(target) ? "Chatting will take you no further. Bring a gift." : target.NextChat > state.Minutes ? Wait(target.NextChat) : null;
        }

        return target.Confidence >= 100 ? "They already trust you completely." : target.NextGift > state.Minutes ? Wait(target.NextGift) : null;
    }

    private string Wait(double until)
    {
        double hours = Math.Max(1, Math.Ceiling((until - session.State.Minutes) / 60));
        return $"Give them {hours:0} more {(hours <= 1 ? "hour" : "hours")}.";
    }

    private Site Home => session.Town.Base(session.State.Cult.SanctumLevel);

    private bool Fits(MissionDefinition definition, Site site)
        => (definition.AtHome && site.Id == Home.Id) || definition.Targets.Contains(site.Kind);

    private bool Trusted(Person person)
        => person.IsProphet || person.Rank >= Rank.Acolyte;

    private bool Single(MissionKind kind)
        => kind is MissionKind.Meeting or MissionKind.Vigil or MissionKind.Collection or MissionKind.Election or MissionKind.StealCodex or MissionKind.Offering or MissionKind.FinalRite or MissionKind.Bail or MissionKind.Jailbreak;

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
        Rest(mission, breather);
        Release(mission);
        if (!mission.Standing)
        {
            signals.Complete();
        }
        Changed?.Invoke();
    }

    private void Abandon(Mission mission)
    {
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

    private void Rest(Mission mission, double minutes)
    {
        if (!mission.Standing)
        {
            return;
        }

        foreach (int id in mission.Members)
        {
            session.State.People[id].DutyResumes = session.State.Minutes + minutes;
        }
    }

    private void Release(Mission mission)
    {
        GameState state = session.State;
        IEnumerable<int> everyone = mission.Members.Concat(mission.Guests);
        if (mission.Target >= 0)
        {
            everyone = everyone.Append(mission.Target);
        }

        foreach (Person person in everyone.Select(id => state.People[id]).Where(person => person.Mission == mission.Id))
        {
            person.Mission = 0;
            person.Activity = Activity.Waiting;
            Robe(person, false);
            // Townsfolk pick their day back up; the prophet stays where they were left.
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
            person.Look = 19;
        }
        else if (person.Look == 19)
        {
            person.Look = 20;
        }
    }
}
