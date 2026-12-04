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
    /// Starts a mission.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="site">The target place, or -1.</param>
    /// <param name="person">The target person, or -1.</param>
    /// <param name="members">The team.</param>
    /// <returns>Why it could not start, or null if it did.</returns>
    string? Launch(MissionKind kind, int site, int person, IReadOnlyList<int> members);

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
    public MissionBoard(IGameSession session, IMissionCatalog catalog, IMissionOdds odds, IMissionOutcomes outcomes, ITownLife life, IFlock flock, ICrowds crowds, IBattlefield battlefield, ISignals signals, IDice dice)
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
        battlefield.Ended += Fought;
    }

    /// <inheritdoc />
    public event Action? Changed;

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

        if (cult.Money < definition.Money)
        {
            return $"Needs ${definition.Money}.";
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

        if (definition.NeedsProphet && !flock.Free(state.Prophet))
        {
            return "The prophet is busy.";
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

        return kind switch
        {
            MissionKind.Collection when cult.LastCollectionDay == state.Day => "The plate has gone round today.",
            MissionKind.Collection when !state.Followers.Any() => "You have nobody to give.",
            MissionKind.Bail or MissionKind.Jailbreak when !state.People.Any(person => (person.IsFollower || person.IsProphet) && person.JailedUntil > state.Minutes) => "Nobody is behind bars.",
            MissionKind.StealCodex when cult.Relics.Contains(Relic.BlackCodex) => "The Codex is already yours.",
            MissionKind.Election when cult.ElectionWon => "Your mayor already sits.",
            MissionKind.Blackmail when state.OfficialsHeld >= state.People.Count(person => person.Role is Role.Mayor or Role.Councillor) => "Every official is yours.",
            _ => state.Missions.Any(mission => mission.Kind == kind && kind is MissionKind.Meeting or MissionKind.Collection or MissionKind.Election or MissionKind.StealCodex or MissionKind.FinalRite or MissionKind.Bail or MissionKind.Jailbreak) ? "Already under way." : null,
        };
    }

    /// <inheritdoc />
    public string? TargetRefusal(MissionKind kind, int site, int person)
    {
        MissionDefinition definition = catalog.Get(kind);
        GameState state = session.State;
        CultState cult = state.Cult;
        if (definition.AtPerson)
        {
            if (person < 0)
            {
                return "Click a person in town.";
            }

            Person target = state.People[person];
            if (target.IsProphet || target.IsFollower)
            {
                return "Already yours.";
            }

            if (target.JailedUntil > state.Minutes || target.Mission != 0)
            {
                return "They cannot talk right now.";
            }

            return null;
        }

        if (site < 0 || !definition.Targets.Contains(session.Town.Sites[site].Kind))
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
            MissionKind.Print when place.Kind == SiteKind.Headquarters && !cult.Upgrades.Contains(Upgrade.PrintingPress) => "The sanctum has no press.",
            MissionKind.Racket when cult.Protected.Contains(site) || cult.Owned.Contains(site) => "They already answer to you.",
            MissionKind.TakeOver when cult.Owned.Contains(site) => "Already yours.",
            MissionKind.TakeOver when !cult.Protected.Contains(site) => "They must pay protection first.",
            MissionKind.TakeOver when cult.Money < place.Type.Price => $"Needs ${place.Type.Price}.",
            MissionKind.SeizeRadio or MissionKind.BuyNewspaper when cult.Owned.Contains(site) => "Already yours.",
            MissionKind.RaiseBillboard when cult.Billboards.Contains(site) => "Already carries your message.",
            _ => null,
        };
    }

    /// <inheritdoc />
    public IReadOnlyList<Site> Targets(MissionKind kind)
        => [.. session.Town.Sites.Where(site => catalog.Get(kind).Targets.Contains(site.Kind) && TargetRefusal(kind, site.Id, -1) is null)];

    /// <inheritdoc />
    public IReadOnlyList<int> Suggest(MissionKind kind)
    {
        MissionDefinition definition = catalog.Get(kind);
        GameState state = session.State;
        // Large parties where numbers help; otherwise only as many as are needed, plus one for safety.
        int wanted = definition.Fight || definition.Kind is MissionKind.FinalRite or MissionKind.Rally or MissionKind.MidnightRite or MissionKind.Election
            ? definition.MaxTeam
            : Math.Min(definition.MaxTeam, definition.MinTeam + 1);
        List<Person> free = [.. state.Followers.Where(flock.Free).OrderByDescending(person => person.Level(definition.Skill)).ThenByDescending(person => person.Loyalty)];
        List<int> team = [];
        if (flock.Free(state.Prophet) && (definition.NeedsProphet || free.Count < definition.MinTeam || definition.AtPerson || definition.Kind is MissionKind.Pamphlets))
        {
            team.Add(0);
        }

        team.AddRange(free.Take(wanted - team.Count).Select(person => person.Id));
        if (team.Count < definition.MinTeam && !team.Contains(0) && flock.Free(state.Prophet))
        {
            team.Add(0);
        }

        return team;
    }

    /// <inheritdoc />
    public string? Launch(MissionKind kind, int site, int person, IReadOnlyList<int> members)
    {
        MissionDefinition definition = catalog.Get(kind);
        GameState state = session.State;
        if ((Refusal(kind) ?? TargetRefusal(kind, site, person)) is string refusal)
        {
            return refusal;
        }

        List<int> team = [.. members.Distinct()];
        if (team.Count < definition.MinTeam)
        {
            return $"Needs at least {definition.MinTeam}.";
        }

        if (team.Count > definition.MaxTeam)
        {
            return $"No more than {definition.MaxTeam}.";
        }

        if (definition.NeedsProphet && !team.Contains(0))
        {
            return "The prophet must lead this.";
        }

        if (!team.All(id => flock.Free(state.People[id])))
        {
            return "Somebody in the team is busy.";
        }

        CultState cult = state.Cult;
        cult.Money -= definition.Money + (kind == MissionKind.TakeOver ? session.Town.Sites[site].Type.Price : 0);
        cult.Supplies -= definition.Supplies;
        cult.Pamphlets -= definition.Pamphlets;
        cult.Essence -= definition.Essence;

        Mission mission = new() { Id = state.NextMission++, Kind = kind, Site = definition.AtPerson ? -1 : site, Target = definition.AtPerson ? person : -1, Members = team };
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

        if (kind is MissionKind.Meeting or MissionKind.Rally)
        {
            Invite(mission);
        }

        signals.Play(Cue.Click);
        Changed?.Invoke();
        return null;
    }

    /// <inheritdoc />
    public void Recall(Mission mission)
    {
        if (mission.Phase == MissionPhase.Fighting)
        {
            return;
        }

        Release(mission);
        Changed?.Invoke();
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

        // Whoever was arrested or laid up on the way drops out.
        foreach (int id in mission.Members.Where(id => state.People[id].JailedUntil > state.Minutes || state.People[id].HurtUntil > state.Minutes).ToList())
        {
            state.People[id].Mission = 0;
            mission.Members.Remove(id);
        }

        if (mission.Members.Count == 0 || (definition.AtPerson && state.People[mission.Target].IsFollower))
        {
            Release(mission);
            Changed?.Invoke();
            return;
        }

        mission.Elapsed += minutes;
        if (mission.Phase == MissionPhase.Gathering)
        {
            Gather(mission, definition);
            return;
        }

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
            foreach (Person member in team.Where(member => !ready && (!member.IsMoving || (int)mission.Elapsed % 6 == 0)))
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

            ready = team.All(member => !member.IsMoving && member.At == mission.Site);
        }

        if (!ready && mission.Elapsed < patience)
        {
            return;
        }

        if (!ready)
        {
            Release(mission);
            Changed?.Invoke();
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
        if (!dice.Chance(minutes / 20))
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
            MissionKind.Panhandle or MissionKind.BakeSale or MissionKind.OddJobs => Bubble.Money,
            MissionKind.Sermon or MissionKind.Rally or MissionKind.HaveAWord => Bubble.Exclaim,
            _ => Bubble.Eye,
        });
        if (mission.Kind is MissionKind.MidnightRite or MissionKind.FinalRite)
        {
            signals.Show(EffectKind.Whisper, member.Position);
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
        GameState state = session.State;
        bool rally = mission.Kind == MissionKind.Rally;
        mission.Guests =
        [
            .. state.People
                .Where(person => !person.IsFollower && !person.IsProphet && person.Mission == 0 && person.Conviction >= (rally ? 10 : 20) && person.Activity is not (Activity.Sleeping or Activity.Jailed or Activity.Recovering))
                .OrderByDescending(person => person.Conviction)
                .Take(rally ? 40 : 12)
                .Select(person => person.Id),
        ];
        foreach (int id in mission.Guests)
        {
            state.People[id].Mission = mission.Id;
            life.Send(state.People[id], mission.Site, Activity.Gathering);
        }
    }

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
        Changed?.Invoke();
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
            // Townsfolk pick their day back up; the prophet stays where he was left.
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
        if (person.IsProphet || !person.IsFollower || session.State.Cult.Stage < 11)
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
