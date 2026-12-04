namespace Markwardt.CultManager;

/// <summary>
/// A plain-minded player, which shows that the campaign can be finished.
/// </summary>
internal sealed class CultBot(GameRig rig)
{
    private readonly Dictionary<int, int> reached = new() { [1] = 1 };

    /// <summary>Gets the day on which each stage was reached.</summary>
    public IReadOnlyDictionary<int, int> Reached => reached;

    private GameState State => rig.State;

    private CultState Cult => rig.Cult;

    /// <summary>
    /// Plays until the town is taken or too many days pass.
    /// </summary>
    /// <param name="days">The most days to play.</param>
    public void Play(int days)
    {
        while (!State.Finished && State.Day <= days)
        {
            Manage();
            rig.Run(rig.Get<IBattlefield>().Current is null ? 20 : 3);
            reached.TryAdd(Cult.Stage, State.Day);
        }
    }

    /// <summary>
    /// Describes where things stand.
    /// </summary>
    /// <returns>The description.</returns>
    public string Report()
        => $"day {State.Day} stage {Cult.Stage} money {Cult.Money} supplies {Cult.Supplies} essence {Cult.Essence} heat {(int)Cult.Heat} followers {State.Followers.Count()} "
            + $"free {State.People.Count(rig.Get<IFlock>().Free)} sanctum {Cult.SanctumLevel} support {(int)State.Support} owned {Cult.Owned.Count} protected {Cult.Protected.Count} voices {Cult.Voices} "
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

        if (Cult.Relics.Contains(Relic.BlackCodex) && Cult.Patron == Patron.None)
        {
            Cult.Patron = Patron.HollowKing;
        }

        Build();
        if (Cult.Stage >= 17 && Cult.Voices >= 2)
        {
            Cult.Campaign = Cult.Money > 800 ? Campaign.Hope : Campaign.None;
        }

        Direct();
    }

    private void Build()
    {
        IHeadquarters headquarters = rig.Get<IHeadquarters>();
        headquarters.Expand();
        // Upgrades are bought only out of spare money, so goals are not starved.
        foreach (UpgradeDefinition upgrade in rig.Get<ISanctumCatalog>().Upgrades)
        {
            if (Cult.Money > (upgrade.Money * 2) + 300 && Cult.Supplies > upgrade.Supplies + 10)
            {
                headquarters.Fit(upgrade.Upgrade);
            }
        }
    }

    private void Direct()
    {
        int stage = Cult.Stage;
        IFlock flock = rig.Get<IFlock>();
        bool calm = Cult.Heat < 50;
        bool room = flock.Count < flock.Capacity;

        Try(MissionKind.Bail, when: Cult.Money > 300);
        if (stage >= 20)
        {
            Try(MissionKind.FinalRite);
        }

        if (stage == 20 && (Cult.Essence < 100 || Cult.Supplies < 30))
        {
            Try(MissionKind.MidnightRite);
        }

        Try(MissionKind.Election, when: stage == 18 && State.Support >= 35);
        Try(MissionKind.Rally, when: stage >= 19 && State.Support < 65);
        Try(MissionKind.StormPrecinct, when: stage == 15 && State.People.Count(flock.Free) >= 12);
        Try(MissionKind.Blackmail, when: stage >= 16 && Cult.Blackmailed.Count < 4);
        Try(MissionKind.SeizeRadio, when: stage >= 17);
        Try(MissionKind.BuyNewspaper, when: stage >= 17);
        Try(MissionKind.RaiseBillboard, when: stage >= 17 && Cult.Money > 800);
        Try(MissionKind.StealCodex, when: stage >= 11);
        Try(MissionKind.Ambush, when: stage == 14 && State.People.Count(flock.Free) >= 8);
        Try(MissionKind.Curse, when: stage >= 13 && (Cult.Count(Counter.Hexes) < 3 || Cult.Heat > 40) && Cult.Essence > 30);
        Try(MissionKind.MidnightRite, when: stage >= 12 && (stage == 12 || Cult.Essence < (stage >= 20 ? 110 : 70)) && Cult.Supplies >= 5);
        Try(MissionKind.Reagents, when: stage >= 12 && Cult.Essence < 40);
        Try(MissionKind.TakeOver, when: stage >= 9 && Cult.Owned.Count < 6);
        Try(MissionKind.Racket, when: stage >= 8 && calm && Cult.Protected.Count + Cult.Owned.Count < 7);
        Try(MissionKind.Burglary, when: stage >= 7 && calm && (stage == 7 || Cult.Money < 500));
        Try(MissionKind.Shoplift, when: stage >= 6 && calm && (stage == 6 || Cult.Supplies < 20));
        Try(MissionKind.Pickpocket, when: stage == 6 && calm);
        Try(MissionKind.BankJob, when: stage >= 10 && calm && Cult.Heat < 30);
        Try(MissionKind.Smuggling, when: stage >= 10 && calm);

        Try(MissionKind.Meeting, when: stage >= 3 && (room || Cult.Count(Counter.Meetings) == 0) && Cult.Supplies >= 2);
        Try(MissionKind.Collection, when: stage >= 4);
        Try(MissionKind.Print, when: Cult.Pamphlets < 10 && Cult.Money >= 15);
        Try(MissionKind.Pamphlets, when: room || stage <= 2);
        Try(MissionKind.Sermon, when: room);
        Try(MissionKind.HaveAWord, when: room && stage <= 6);
        Try(MissionKind.NightRecruiting, when: room && Cult.Money > 100);
        Try(MissionKind.DoorKnocking, when: room);
        Try(MissionKind.Scavenge, when: stage >= 5 && Cult.Supplies < 130);
        Try(MissionKind.DumpsterDive, when: Cult.Supplies < 25);
        Try(MissionKind.OddJobs, when: Cult.Money < 12000);
        Try(MissionKind.BakeSale, when: Cult.Money < 12000);
        Try(MissionKind.Panhandle, when: Cult.Money < 100);
    }

    private void Try(MissionKind kind, bool when = true)
    {
        IMissionBoard board = rig.Get<IMissionBoard>();
        if (!when || board.Refusal(kind) is not null || State.Missions.Any(mission => mission.Kind == kind))
        {
            return;
        }

        MissionDefinition definition = rig.Get<IMissionCatalog>().Get(kind);
        List<int> team = [.. board.Suggest(kind)];
        if (team.Count < definition.MinTeam)
        {
            return;
        }

        if (definition.AtPerson)
        {
            Person? listener = State.People.Where(person => board.TargetRefusal(kind, -1, person.Id) is null).MaxBy(person => (person.Susceptibility * 100) + person.Conviction);
            if (listener is not null)
            {
                board.Launch(kind, -1, listener.Id, team);
            }

            return;
        }

        IMissionOdds odds = rig.Get<IMissionOdds>();
        ICrowds crowds = rig.Get<ICrowds>();
        Site? best = board.Targets(kind)
            .OrderByDescending(site => odds.Estimate(definition, site.Id, -1, team).Percent)
            .ThenByDescending(site => crowds.Near(site.Id).Count(person => !person.IsFollower && !person.IsProphet))
            .FirstOrDefault();
        if (best is not null && (definition.Fight || odds.Estimate(definition, best.Id, -1, team).Percent >= 45))
        {
            board.Launch(kind, best.Id, -1, team);
        }
    }
}
