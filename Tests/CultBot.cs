namespace Markwardt.CultManager;

/// <summary>
/// A plain-minded player, which shows that the campaign can be finished.
/// </summary>
internal sealed class CultBot(GameRig rig)
{
    private readonly Dictionary<int, int> reached = new() { [1] = 1 };
    private bool saving;
    private readonly Approach[] gifts = [Approach.Lavish, Approach.Present, Approach.Meal, Approach.Coffee, Approach.Talk];

    /// <summary>Gets the day on which each stage was reached.</summary>
    public IReadOnlyDictionary<int, int> Reached => reached;

    private GameState State => rig.State;

    private CultState Cult => rig.Cult;

    private IMissionBoard Board => rig.Get<IMissionBoard>();

    private IFlock Flock => rig.Get<IFlock>();

    private IDuties Duties => rig.Get<IDuties>();

    /// <summary>
    /// Plays until the town is taken or too many days pass.
    /// </summary>
    /// <param name="days">The most days to play.</param>
    public void Play(int days)
    {
        while (!State.Finished && State.Day <= days)
        {
            Manage();
            rig.Run(rig.Get<IBattlefield>().Current is null ? 15 : 3);
            reached.TryAdd(Cult.Stage, State.Day);
        }
    }

    /// <summary>
    /// Describes where things stand.
    /// </summary>
    /// <returns>The description.</returns>
    public string Report()
        => $"day {State.Day} stage {Cult.Stage} money {Cult.Money} supplies {Cult.Supplies} essence {Cult.Essence} heat {(int)Cult.Heat} followers {State.Followers.Count()}/{Flock.Capacity} "
            + $"lost {State.People.Count(person => person.Gone)} free {State.People.Count(Flock.Free)} home {Cult.SanctumLevel} depth {Cult.DarkLevel} support {(int)State.Support} controlled {State.Controlled.Count()} protected {Cult.Protected.Count} voices {State.Voices} "
            + $"counters [{string.Join(' ', Cult.Counters.Select(pair => $"{pair.Key}={pair.Value}"))}] stages [{string.Join(' ', reached.Select(pair => $"{pair.Key}@{pair.Value}"))}]";

    private void Manage()
    {
        if (rig.Get<IBattlefield>().Current is not null)
        {
            ISorcery sorcery = rig.Get<ISorcery>();
            sorcery.Cast(SpellKind.Shade);
            sorcery.Cast(SpellKind.Dread);
            sorcery.Cast(SpellKind.Hex);
            sorcery.Cast(SpellKind.Mend);
            return;
        }

        Answer();
        if (Cult.Relics.Contains(Relic.BlackCodex) && Cult.Patron == Patron.None)
        {
            Cult.Patron = Patron.HollowKing;
        }

        Build();
        Favours();
        if (Cult.Stage >= 23 && State.Voices >= 1)
        {
            Cult.Campaign = Cult.Money > 800 ? Campaign.Hope : Campaign.None;
        }

        // Money with nothing else to do goes on good works.
        if (Cult.Stage >= 22 && Cult.Money > 12000)
        {
            foreach (PublicWorkDefinition work in rig.Get<IPublicWorks>().All)
            {
                rig.Get<IPublicWorks>().Fund(work.Kind);
            }
        }

        Darkness();
        Direct();
        Recruit();
        Work();
    }

    // Whatever happens is answered, taking the choices in turn from one day to the next.
    private void Answer()
    {
        IHappenings happenings = rig.Get<IHappenings>();
        if (happenings.Waiting is not Happening waiting)
        {
            return;
        }

        int[] open = [.. Enumerable.Range(0, waiting.Choices.Count).Where(choice => happenings.Refusal(choice) is null)];
        happenings.Choose(open[State.Day % open.Length]);
    }

    private void Build()
    {
        IHeadquarters headquarters = rig.Get<IHeadquarters>();
        headquarters.Expand();
        // Upgrades are bought only out of spare money, so goals are not starved.
        foreach (UpgradeDefinition upgrade in rig.Get<ISanctumCatalog>().Upgrades)
        {
            if (Cult.Money > (upgrade.Money * 2) + 500 && Cult.Supplies > upgrade.Supplies + 10)
            {
                headquarters.Fit(upgrade.Upgrade);
            }
        }
    }

    private void Favours()
    {
        IHoldings holdings = rig.Get<IHoldings>();
        if (Cult.Heat > 50)
        {
            holdings.Use(PowerKind.DropCharges);
        }

        holdings.Use(PowerKind.ReleasePrisoners);
        holdings.Use(PowerKind.HouseCalls);
    }

    private void Darkness()
    {
        IDarkArts arts = rig.Get<IDarkArts>();
        int wanted = Cult.Stage switch
        {
            >= 26 => 4,
            >= 21 => 3,
            >= 19 => 2,
            >= 18 => 1,
            _ => 0,
        };
        foreach (Person person in State.Followers.Where(person => person.Owns < 0).OrderByDescending(person => person.Level(Skill.Charm)).ToList())
        {
            if (Cult.Stage >= 19 && Cult.Money > 800)
            {
                arts.Promote(person);
            }
        }

        if (Cult.DarkLevel >= wanted || arts.Next is not DarkDepth next)
        {
            return;
        }

        List<Person> eligible = [.. State.People.Where(person => arts.Eligible(person) && Flock.Free(person)).OrderBy(person => person.Rank).ThenBy(person => person.Role == Role.Officer)];
        List<Person> acolytes = [.. eligible.Where(person => person.Rank >= Rank.Acolyte).Take(next.Acolytes)];
        List<int> victims = [.. acolytes.Concat(eligible.Where(person => person.Rank == Rank.Follower)).Take(next.Offerings).Select(person => person.Id)];
        if (victims.Count == next.Offerings && acolytes.Count == next.Acolytes)
        {
            Board.Sacrifice(victims);
        }
    }

    private void Direct()
    {
        int stage = Cult.Stage;
        bool calm = Cult.Heat < 45;
        bool room = Flock.Count < Flock.Capacity;

        Try(MissionKind.Bail, when: Cult.Money > 300);
        Try(MissionKind.FinalRite, when: stage >= 26);
        Try(MissionKind.Rally, when: stage == 25 && State.Support < 65);
        Try(MissionKind.Election, when: stage == 24 && State.Support >= 30);
        Try(MissionKind.RaiseBillboard, when: stage >= 24 && Cult.Money > 800);
        Try(MissionKind.Blackmail, when: stage >= 22 && State.OfficialsHeld < 3);
        Try(MissionKind.StormPrecinct, when: stage == 21 && Cult.DarkLevel >= 3 && State.People.Count(Flock.Free) >= 12);
        Try(MissionKind.Ambush, when: stage == 20 && Cult.Count(Counter.PoliceFightsWon) < 2 && State.People.Count(Flock.Free) >= 8);
        Try(MissionKind.Curse, when: stage >= 19 && Cult.Heat > 40 && Cult.Essence > 40);
        Try(MissionKind.MidnightRite, when: stage >= 18 && Cult.Essence < (stage >= 26 ? 110 : 80) && Cult.Supplies >= 8);
        Try(MissionKind.StealCodex, when: stage >= 17);
        Try(MissionKind.BankJob, when: stage >= 15 && calm && Cult.Heat < 25);
        Try(MissionKind.Smuggling, when: stage >= 15 && calm);
        Try(MissionKind.Racket, when: stage >= 14 && calm && Cult.Protected.Count + State.Controlled.Count() < 5);
        Try(MissionKind.Burglary, when: stage >= 12 && calm && (stage == 12 || Cult.Money < 400));

        Try(MissionKind.Vigil, when: stage >= 10 && Cult.Money >= 10 && Cult.Supplies >= 3 && (room || Cult.Count(Counter.Vigils) == 0) && Willing() >= (Cult.Count(Counter.Vigils) == 0 ? 1 : 2));
        Try(MissionKind.Meeting, when: stage >= 8 && Cult.Supplies >= 2 && (room || Cult.Count(Counter.Meetings) == 0));
        Try(MissionKind.Collection, when: stage >= 9);
    }

    private int Willing()
    {
        IRecruiting recruiting = rig.Get<IRecruiting>();
        return State.People.Count(person => !person.IsFollower && !person.IsProphet && !person.Gone && person.Confidence >= recruiting.Trust && recruiting.Reluctance(person) is null);
    }

    // Who the stage calls for in particular, most wanted first.
    private int Wanted(Person person)
    {
        int stage = Cult.Stage;
        SiteKind? runs = person.Owns >= 0 ? rig.Session.Town.Sites[person.Owns].Kind : null;
        if (stage >= 23 && runs is SiteKind.RadioStation or SiteKind.Newspaper)
        {
            return 6;
        }

        if (stage >= 22 && person.Role is Role.Mayor or Role.Councillor)
        {
            return 5;
        }

        if (stage >= 16 && person.Role == Role.Officer && !State.Followers.Any(follower => follower.Role == Role.Officer))
        {
            return 4;
        }

        if (stage is >= 13 and <= 15 && runs is not null && State.Controlled.Count() < (stage == 15 ? 3 : 1))
        {
            return runs is SiteKind.Motel or SiteKind.Diner or SiteKind.Supermarket or SiteKind.Hardware or SiteKind.Factory ? 3 : 2;
        }

        return 0;
    }

    private void Recruit()
    {
        // With nobody to earn for them, the prophet must break off and fill their pockets.
        saving = Cult.Money < (State.Followers.Any() ? 10 : 8) || (saving && Cult.Money < 40);
        if (Cult.Stage < 2 || (saving && !State.Followers.Any()))
        {
            if (saving && State.Prophet.Doing is DutyKind.Befriend or DutyKind.Rite)
            {
                Duties.Stop(State.Prophet);
            }

            return;
        }

        IRecruiting recruiting = rig.Get<IRecruiting>();
        bool room = Flock.Count < Flock.Capacity;
        // The first vigil is asked for even with the roof full, and somebody has to be won over for it.
        bool vigil = Cult.Stage >= 10 && Cult.Count(Counter.Vigils) == 0 && Willing() == 0;
        List<Person> prospects =
        [
            .. State.People
                .Where(person => !person.IsFollower && !person.IsProphet && !person.Gone && person.Known && recruiting.Reluctance(person) is null && (room || vigil || Wanted(person) > 0))
                // Nobody waits about for somebody in their bed or at their work.
                .Where(person => person.Attending || rig.Get<ITimetable>().Occupied(person, State.Minutes) is null)
                .OrderByDescending(Wanted)
                .ThenByDescending(person => person.Brainwash)
                .ThenByDescending(person => person.Confidence + (person.Susceptibility * 40) - (person.Tier * 10))
                .Take(Cult.Stage < 6 ? 2 : 6),
        ];

        // With the roof full, somebody ordinary makes way for somebody the stage calls for.
        if (!room && Cult.Stage >= 13 && prospects.Any(person => Wanted(person) > 0 && person.Confidence >= recruiting.Trust)
            && State.Followers.FirstOrDefault(person => person.Owns < 0 && person.Rank == Rank.Follower && person.Role != Role.Officer && Flock.Free(person)) is Person leaving)
        {
            Flock.Lose(leaving, $"{leaving.Name} makes way.");
            leaving.Confidence = 0;
        }

        // Anybody no longer worth the trouble is left alone.
        foreach (Person worker in State.People.Where(worker => worker.Doing is DutyKind.Befriend or DutyKind.Rite && !prospects.Any(person => person.Id == worker.Subject) && State.People[worker.Subject].Known).ToList())
        {
            Duties.Stop(worker);
        }

        foreach (Person person in prospects)
        {
            Win(person);
        }

        // Somebody new to meet whenever the list runs thin or somebody particular is called for.
        if (State.People.Any(worker => worker.Doing == DutyKind.Befriend && !State.People[worker.Subject].Known))
        {
            return;
        }

        Person? stranger = State.People
            .Where(person => !person.IsFollower && !person.IsProphet && !person.Known && !person.Gone && recruiting.Reluctance(person) is null)
            .Where(person => Wanted(person) > 0 || prospects.Count(other => other.Susceptibility >= 0.9) < 3)
            .OrderByDescending(Wanted)
            // Nobody is sought out in their bed or at their work.
            .ThenByDescending(person => rig.Get<ITimetable>().Occupied(person, State.Minutes) is null)
            .ThenByDescending(person => rig.Get<ICrowds>().Visible(person))
            .ThenBy(person => person.Position.DistanceSquaredTo(State.Prophet.Position))
            .FirstOrDefault();
        if (stranger is not null && Spare(DutyKind.Befriend, stranger, Approach.Talk) is Person greeter)
        {
            Duties.Assign(greeter, DutyKind.Befriend, stranger.Id);
        }
    }

    // Rites once they will sit through them, otherwise the best treat that can be afforded.
    private void Win(Person person)
    {
        IRecruiting recruiting = rig.Get<IRecruiting>();
        Person? worker = Duties.Worker(person.Id);
        if (worker?.Doing == DutyKind.Rite)
        {
            return;
        }

        if (person.Confidence >= recruiting.Trust && (worker is { } holder && Duties.Refusal(holder, DutyKind.Rite, person.Id) is null ? holder : Spare(DutyKind.Rite, person, Approach.Talk)) is Person leader)
        {
            Duties.Assign(leader, DutyKind.Rite, person.Id);
            return;
        }

        foreach (Approach gift in gifts)
        {
            bool affordable = gift switch
            {
                Approach.Lavish => person.Tier >= 3 && Cult.Money > 600,
                Approach.Present => Cult.Money > 150,
                Approach.Talk => true,
                _ => Cult.Money > rig.Get<IDailyRound>().Forecast().Upkeep + 5 || rig.Get<IDutyRules>().Price(gift) == 0,
            };
            if (!affordable)
            {
                continue;
            }

            Person? sent = worker is not null && Duties.Refusal(worker, DutyKind.Befriend, person.Id, gift) is null ? worker : Spare(DutyKind.Befriend, person, gift);
            if (sent is not null && Duties.Assign(sent, DutyKind.Befriend, person.Id, gift) is null)
            {
                return;
            }
        }
    }

    // The prophet when not already winning somebody, or an idle follower who is able.
    private Person? Spare(DutyKind kind, Person subject, Approach approach)
        => State.People
            .Where(worker => (worker.IsProphet || worker.IsFollower) && Flock.Free(worker) && worker.Doing is not (DutyKind.Befriend or DutyKind.Rite))
            .Where(worker => Duties.Refusal(worker, kind, subject.Id, approach) is null)
            .OrderByDescending(worker => worker.IsProphet)
            .FirstOrDefault();

    // Those not winning anybody see to whatever the stage asks for, then to money and goods.
    private void Work()
    {
        IDutyRules rules = rig.Get<IDutyRules>();
        int stage = Cult.Stage;
        bool calm = Cult.Heat < 45;
        bool room = Flock.Count < Flock.Capacity;
        bool poor = Cult.Money < (stage >= 7 ? 15000 : 400);
        Person prophet = State.Prophet;
        if (prophet.Doing is not (DutyKind.Befriend or DutyKind.Rite) && Flock.Free(prophet))
        {
            // With nobody in particular to see to, a whole street is worked at once.
            DutyKind[] speaking = [DutyKind.Sermon, DutyKind.DoorKnocking];
            DutyKind spare = stage >= 8 && Cult.Money > 30 && Cult.Supplies < 5 ? DutyKind.Dig : DutyKind.Beg;
            Duties.Assign(prophet, speaking.FirstOrDefault(kind => room && State.Followers.Any() && Duties.Refusal(prophet, kind) is null, spare));
        }

        List<Person> hands = [.. State.Followers.Where(person => person.Doing is not (DutyKind.Befriend or DutyKind.Rite))];
        List<DutyKind> wanted = [];
        if (stage >= 7 && Cult.Pamphlets < 15 && Cult.Money >= 40)
        {
            wanted.Add(DutyKind.Print);
        }

        if (stage >= 7 && (stage == 7 || (room && Cult.Count(Counter.PamphletRuns) < 40)))
        {
            wanted.Add(DutyKind.Pamphlets);
        }

        if (stage >= 11 && calm && (stage == 11 || Cult.Supplies < 20))
        {
            wanted.Add(DutyKind.Shoplift);
        }

        if (stage >= 19 && Cult.Essence < 60)
        {
            wanted.Add(DutyKind.Reagents);
        }

        if (stage >= 10 && Cult.Supplies < 130)
        {
            wanted.Add(DutyKind.Scavenge);
            wanted.Add(DutyKind.Scavenge);
        }

        if (stage >= 7 && room && Cult.Pamphlets >= 15)
        {
            wanted.Add(DutyKind.Pamphlets);
        }

        DutyKind earning = stage >= 9 && Cult.Supplies > 40 ? DutyKind.BakeSale : stage >= 7 ? DutyKind.OddJobs : DutyKind.Beg;
        foreach (Person follower in hands)
        {
            DutyKind choice = wanted.FirstOrDefault(kind => Duties.Refusal(follower, kind) is null && (kind != DutyKind.Pamphlets || Cult.Pamphlets > 0), poor ? earning : DutyKind.Beg);
            wanted.Remove(choice);
            Duties.Assign(follower, choice);
        }
    }

    private void Try(MissionKind kind, bool when = true)
    {
        if (!when || Board.Refusal(kind) is not null || State.Missions.Any(mission => mission.Kind == kind))
        {
            return;
        }

        MissionDefinition definition = rig.Get<IMissionCatalog>().Get(kind);
        List<int> team = [.. Board.Suggest(kind)];
        if (team.Count < definition.MinTeam)
        {
            return;
        }

        IMissionOdds odds = rig.Get<IMissionOdds>();
        ICrowds crowds = rig.Get<ICrowds>();
        Site? best = Board.Targets(kind)
            .OrderByDescending(site => odds.Estimate(definition, site.Id, team).Percent)
            .ThenByDescending(site => crowds.Near(site.Id).Count(person => !person.IsFollower && !person.IsProphet))
            .FirstOrDefault();
        if (best is not null && (definition.Fight || odds.Estimate(definition, best.Id, team).Percent >= 45))
        {
            Board.Launch(kind, best.Id, team);
        }
    }
}
