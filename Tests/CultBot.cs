namespace Markwardt.CultManager;

/// <summary>
/// A plain-minded player, which shows that the campaign can be finished.
/// </summary>
internal sealed class CultBot(GameRig rig)
{
    private readonly Dictionary<int, int> reached = new() { [1] = 1 };
    private bool saving;
    private (DutyKind Kind, int Post)? search;
    private readonly Approach[] gifts = [Approach.Lavish, Approach.Present, Approach.Meal, Approach.Coffee, Approach.Talk];

    /// <summary>Gets the day on which each reputation level was reached.</summary>
    public IReadOnlyDictionary<int, int> Reached => reached;

    private GameState State => rig.State;

    private CultState Cult => rig.Cult;

    private int Level => rig.Cult.ReputationLevel;

    // What a sum of the first days comes to now.
    private int Worth => rig.Get<IReputationCatalog>().Get(Level).Worth;

    private IMissionBoard Board => rig.Get<IMissionBoard>();

    private IFlock Flock => rig.Get<IFlock>();

    private IDuties Duties => rig.Get<IDuties>();

    /// <summary>
    /// Plays until the town is taken or too many days pass.
    /// </summary>
    /// <param name="days">The most days to play.</param>
    public void Play(int days)
    {
        int valley = rig.Get<IReputationCatalog>().Valley;
        while (State.Level <= valley && State.Day <= days)
        {
            Manage();
            rig.Run(rig.Get<IBattlefield>().Current is null ? 15 : 3);
            reached.TryAdd(Level, State.Day);
        }
    }

    /// <summary>
    /// Describes where things stand.
    /// </summary>
    /// <returns>The description.</returns>
    public string Report()
        => $"day {State.Day} level {Level} reputation {Cult.Reputation} funds {Cult.Funds} supplies {Cult.Supplies} essence {Cult.Essence} heat {(int)Cult.Heat} followers {State.Followers.Count()}/{Flock.Capacity} "
            + $"lost {State.People.Count(person => person.Gone)} free {State.People.Count(Flock.Free)} home {Cult.SanctumLevel} depth {Cult.DarkLevel} support {(int)State.Support} controlled {State.Controlled.Count()} protected {Cult.Protected.Count} voices {State.Voices} "
            + $"counters [{string.Join(' ', Cult.Counters.Select(pair => $"{pair.Key}={pair.Value}"))}] levels [{string.Join(' ', reached.Select(pair => $"{pair.Key}@{pair.Value}"))}]";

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
        if (Level >= 11 && State.Voices >= 1)
        {
            Cult.Campaign = Cult.Funds > 80000 ? Campaign.Hope : Campaign.None;
        }

        if (Level >= 11)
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
        // Upgrades are bought only out of spare funds, so goals are not starved.
        foreach (UpgradeDefinition upgrade in rig.Get<ISanctumCatalog>().Upgrades)
        {
            if (Cult.Funds > (upgrade.Funds * 2) + (500 * Worth) && Cult.Supplies > upgrade.Supplies + 10)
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
        int wanted = Level switch
        {
            >= 12 => 4,
            >= 10 => 3,
            >= 9 => 2,
            _ => 0,
        };
        foreach (Person person in State.Followers.Where(person => person.Owns < 0).OrderByDescending(person => person.Level(Skill.Charm)).ToList())
        {
            if (Level >= 9 && Cult.Funds > 80000)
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
        bool calm = Cult.Heat < 45;
        bool room = Flock.Count < Flock.Capacity;

        Try(MissionKind.Bail, when: Cult.Funds > 7500);
        Try(MissionKind.FinalRite, when: Level >= 12);
        Try(MissionKind.Rally, when: Level >= 12);
        Try(MissionKind.Election, when: Level >= 12 && State.Support >= 30);
        Try(MissionKind.RaiseBillboard, when: Level >= 11);
        Try(MissionKind.Blackmail, when: Level >= 11);
        Try(MissionKind.StormPrecinct, when: Level == 10 && Cult.DarkLevel >= 2 && State.People.Count(Flock.Free) >= 12);
        Try(MissionKind.Ambush, when: Level == 10 && State.People.Count(Flock.Free) >= 8);
        Try(MissionKind.Curse, when: (Level == 10 && Cult.Essence > 20) || (Level > 10 && Cult.Heat > 40 && Cult.Essence > 40));
        Try(MissionKind.MidnightRite, when: Level >= 9 && (Level == 9 || Cult.Essence < (Level >= 12 ? 110 : 80)));
        Try(MissionKind.StealCodex, when: Level >= 9);
        Try(MissionKind.BankJob, when: Level >= 8 && Cult.Heat < 25);
        Try(MissionKind.Smuggling, when: Level >= 8 && calm);
        Try(MissionKind.Racket, when: Level >= 7 && calm && (Level == 7 || Cult.Protected.Count + State.Controlled.Count() < 8));
        Try(MissionKind.Burglary, when: Level >= 6 && calm && (Level == 6 || Cult.Funds < 400 * Worth));

        Try(MissionKind.Vigil, when: Level >= 5 && Cult.Funds >= 50 && Cult.Supplies >= 3 && (room || Level == 5) && Willing() >= (Level == 5 ? 1 : 2));
        Try(MissionKind.Meeting, when: Level >= 4 && Cult.Supplies >= 2 && (room || Level == 4));
        Try(MissionKind.Collection, when: Level >= 4);
    }

    private int Willing()
    {
        IRecruiting recruiting = rig.Get<IRecruiting>();
        return State.People.Count(person => !person.IsFollower && !person.IsProphet && !person.Gone && person.Confidence >= recruiting.Trust && recruiting.Reluctance(person) is null);
    }

    // Who is wanted in particular, most wanted first: whoever runs the town's voices, then a business or two.
    private int Wanted(Person person)
    {
        SiteKind? runs = person.Owns >= 0 ? rig.Session.Town.Sites[person.Owns].Kind : null;
        if (Level >= 11 && runs is SiteKind.RadioStation or SiteKind.Newspaper)
        {
            return 6;
        }

        if (Level is >= 7 and <= 9 && runs is not null && State.Controlled.Count() < 3)
        {
            return runs is SiteKind.Motel or SiteKind.Diner or SiteKind.Supermarket or SiteKind.Hardware or SiteKind.Factory ? 3 : 2;
        }

        return 0;
    }

    private void Recruit()
    {
        search = null;
        // With nobody to earn for them, the prophet must break off and fill their pockets.
        saving = Cult.Funds < (State.Followers.Any() ? 10 : 8) || (saving && Cult.Funds < 40);
        if (Level < 2 || (saving && !State.Followers.Any()))
        {
            if (saving && State.Prophet.Doing is DutyKind.Befriend or DutyKind.Rite)
            {
                Duties.Stop(State.Prophet);
            }

            return;
        }

        IRecruiting recruiting = rig.Get<IRecruiting>();
        bool room = Flock.Count < Flock.Capacity;
        // Where a vigil or time spent with people earns reputation, it is sought even with the roof full.
        bool vigil = Level == 5 && Willing() == 0;
        bool courting = Level is 2 or 4 or 7;
        List<Person> prospects =
        [
            .. State.People
                .Where(person => !person.IsFollower && !person.IsProphet && !person.Gone && person.Known && recruiting.Reluctance(person) is null && (room || vigil || Wanted(person) > 0 || (courting && person.Confidence < recruiting.Trust)))
                .OrderByDescending(Wanted)
                .ThenByDescending(person => person.Brainwash)
                .ThenByDescending(person => person.Confidence + (person.Susceptibility * 40) - (person.Tier * 10))
                .Take(Level < 3 ? 2 : 6),
        ];

        // With the roof full, somebody ordinary makes way for somebody the stage calls for.
        if (!room && Level >= 7 && prospects.Any(person => Wanted(person) > 0 && person.Confidence >= recruiting.Trust)
            && State.Followers.FirstOrDefault(person => person.Owns < 0 && person.Rank == Rank.Follower && person.Role != Role.Officer && Flock.Free(person)) is Person leaving)
        {
            Flock.Lose(leaving, $"{leaving.Name} makes way.");
            leaving.Confidence = 0;
        }

        // Anybody no longer worth the trouble is left alone.
        foreach (Person worker in State.People.Where(worker => worker.Doing is DutyKind.Befriend or DutyKind.Rite && !prospects.Any(person => person.Id == worker.Subject)).ToList())
        {
            Duties.Stop(worker);
        }

        foreach (Person person in prospects)
        {
            Win(person);
        }

        // Somebody particular is paid for; otherwise the bins are gone through whenever the list runs thin.
        IDutyRules rules = rig.Get<IDutyRules>();
        Person? sought = State.People
            .Where(person => !person.IsFollower && !person.IsProphet && !person.Known && !person.Gone && Wanted(person) > 0 && recruiting.Reluctance(person) is null)
            .OrderByDescending(Wanted)
            .FirstOrDefault();
        if (sought is not null && Level >= 7 && Cult.Funds > 100 * Worth)
        {
            search = (DutyKind.Informant, sought.Work >= 0 ? sought.Work : sought.Home);
        }
        else if (prospects.Count(other => other.Susceptibility >= 0.9) < 3 || (courting && prospects.Count < 2))
        {
            if (rules.Unfound(DutyKind.Dig).Count > 0)
            {
                search = (DutyKind.Dig, -1);
            }
            else if (Level >= 3 && Cult.Funds > 40)
            {
                search = (DutyKind.StakeOut, -1);
            }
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
                Approach.Lavish => (person.Tier >= 3 || Level == 7) && Cult.Funds > 15000,
                Approach.Present => Cult.Funds > (Level == 4 ? 300 : 150 * Worth),
                Approach.Talk => true,
                _ => Cult.Funds > rig.Get<IDailyRound>().Forecast().Upkeep + 5 || rig.Get<IDutyRules>().Price(gift) == 0,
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

    // Those not winning anybody see to whatever earns reputation, then to funds and goods.
    private void Work()
    {
        IDutyRules rules = rig.Get<IDutyRules>();
        bool calm = Cult.Heat < 45;
        bool room = Flock.Count < Flock.Capacity;
        bool poor = Cult.Funds < (Level >= 3 ? 15000 * Worth : 400);
        Person prophet = State.Prophet;
        if (prophet.Doing is not (DutyKind.Befriend or DutyKind.Rite) && Flock.Free(prophet))
        {
            // With nobody in particular to see to, a whole street is worked at once.
            DutyKind[] speaking = [DutyKind.Sermon, DutyKind.DoorKnocking];
            DutyKind spare = Level == 1 || (Level >= 4 && Cult.Funds > 30 && Cult.Supplies < 5) ? DutyKind.Dig : DutyKind.Beg;
            // With nobody else to send, the prophet looks into people themselves.
            if (!State.Followers.Any() && !saving && search is (DutyKind own, _))
            {
                spare = own;
            }

            Duties.Assign(prophet, speaking.FirstOrDefault(kind => (room || Level is 3 or 5) && State.Followers.Any() && Duties.Refusal(prophet, kind) is null, spare));
        }

        List<Person> hands = [.. State.Followers.Where(person => person.Doing is not (DutyKind.Befriend or DutyKind.Rite))];
        if (search is (DutyKind kind, int post)
            && hands.Where(hand => Flock.Free(hand) && Duties.Refusal(hand, kind) is null).OrderByDescending(hand => hand.Doing == kind).FirstOrDefault() is Person looker
            && Duties.Assign(looker, kind, post: post) is null)
        {
            hands.Remove(looker);
        }

        List<DutyKind> wanted = [];
        if (Level >= 3 && Cult.Pamphlets < 15 && Cult.Funds >= 40)
        {
            wanted.Add(DutyKind.Print);
        }

        if (Level == 3)
        {
            wanted.AddRange(Enumerable.Repeat(DutyKind.Pamphlets, hands.Count));
        }

        if (Level >= 4 && Cult.Supplies < (Level == 4 ? 15 : 20))
        {
            wanted.Add(DutyKind.Scavenge);
        }

        if (Level == 4 && Cult.Supplies >= 8)
        {
            wanted.AddRange(Enumerable.Repeat(DutyKind.BakeSale, hands.Count / 2));
        }

        if (Level == 6 && calm)
        {
            wanted.AddRange(Enumerable.Range(0, hands.Count).Select(index => index % 2 == 0 ? DutyKind.Shoplift : DutyKind.Pickpocket));
        }

        if (Level >= 9 && Cult.Essence < 60)
        {
            wanted.Add(DutyKind.Reagents);
        }

        if (Level == 9)
        {
            wanted.AddRange(Enumerable.Repeat(DutyKind.Reagents, hands.Count / 3));
        }

        if (Level >= 4 && Cult.Supplies < 130)
        {
            wanted.Add(DutyKind.Scavenge);
            wanted.Add(DutyKind.Scavenge);
        }

        if (Level >= 3 && room && Cult.Pamphlets >= 15)
        {
            wanted.Add(DutyKind.Pamphlets);
        }

        // Petty crime pays many times what honest work does, until the syndicate's jobs pay far more and want the police quiet.
        DutyKind earning = Level is 6 or 7 && Cult.Heat < (Level == 6 ? 20 : 45) ? DutyKind.Pickpocket : Level >= 4 && Cult.Supplies > 40 ? DutyKind.BakeSale : Level >= 3 ? DutyKind.OddJobs : DutyKind.Beg;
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
