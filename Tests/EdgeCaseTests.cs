namespace Markwardt.CultManager;

internal sealed class EdgeCaseTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void SomebodyDefendingTheDoorCannotBeSentOnAnErrand()
    {
        GameRig rig = Settled(5);
        Person defender = Follower(rig);
        Person idle = Follower(rig);
        rig.Get<IBattlefield>().Start(0, rig.Get<IHeadquarters>().Base.Id, [defender.Id], 3, 0);

        rig.Get<IFlock>().Free(defender).ShouldBeFalse();
        rig.Get<IFlock>().Free(idle).ShouldBeTrue();
        rig.Get<IMissionBoard>().Volunteer(MissionKind.Collection).ShouldBe(idle.Id);

        rig.State.Skirmishes.Clear();

        rig.Get<IFlock>().Free(defender).ShouldBeTrue();
    }

    [Test]
    public void ABusinessThatJoinsStopsPayingForProtection()
    {
        GameRig rig = Settled(7);
        Site diner = rig.Session.Town.First(SiteKind.Diner);
        rig.Cult.Protected.Add(diner.Id);
        rig.Get<IDailyRound>().Forecast().Protection.ShouldBe(diner.Type.Protection);

        rig.Get<IFlock>().Join(rig.State.People.First(person => person.Owns == diner.Id));

        rig.Get<IDailyRound>().Forecast().Protection.ShouldBe(0);
        rig.Get<IDailyRound>().Forecast().Business.ShouldBe(diner.Type.Income);
    }

    [Test]
    public void AMeetingSaysHowManyWouldComeAndHelpersBringMore()
    {
        GameRig rig = Settled(4);
        rig.Cult.SanctumLevel = 4;
        rig.Cult.ReputationLevel = 7;
        // More than enough, since some will be at work or asleep.
        foreach (Person person in rig.State.People.Where(person => !person.IsProphet).Take(60))
        {
            person.Known = true;
            person.Confidence = 20;
            person.Activity = Activity.Waiting;
        }

        IMissionBoard board = rig.Get<IMissionBoard>();

        board.Expected(MissionKind.Meeting, 1).ShouldBe(8);
        board.Expected(MissionKind.Meeting, 3).ShouldBe(12);
        board.Expected(MissionKind.Bail, 1).ShouldBe(0);
    }

    [Test]
    public void AGuestStruckDownOnTheWayIsLeftOutOfTheGathering()
    {
        GameRig rig = Settled(4);
        Person guest = rig.State.People[1];
        Mission meeting = new() { Id = 1, Kind = MissionKind.Meeting, Site = rig.Get<IHeadquarters>().Base.Id, Members = [0], Guests = [guest.Id] };
        rig.State.Missions.Add(meeting);
        rig.State.Prophet.Mission = meeting.Id;
        guest.Mission = meeting.Id;
        rig.Get<IFlock>().Hurt(guest, 48);

        rig.Get<IMissionBoard>().Update(0.1);

        meeting.Guests.ShouldBeEmpty();
        guest.Mission.ShouldBe(0);
    }

    [Test]
    public void WhoeverDropsOutOfAMissionPutsTheirHoodDown()
    {
        GameRig rig = Settled(9);
        rig.Cult.Relics.Add(Relic.BlackCodex);
        Person member = Follower(rig);
        member.Look = 19;
        member.Mission = 1;
        rig.State.Missions.Add(new Mission { Id = 1, Kind = MissionKind.Collection, Site = 0, Members = [member.Id] });
        rig.Get<IFlock>().Jail(member, 1);

        rig.Get<IMissionBoard>().Update(0.1);

        member.Look.ShouldBe(20);
    }

    [Test]
    public void MovingHomeDoesNotGetAProphetUpFromTheirSickbed()
    {
        GameRig rig = Settled(5);
        rig.Cult.Funds = 100000;
        rig.Cult.Supplies = 1000;
        rig.Get<IFlock>().Hurt(rig.State.Prophet, 24);
        rig.State.Prophet.Activity = Activity.Recovering;

        rig.Get<IHeadquarters>().Expand().ShouldBeTrue();

        rig.State.Prophet.Activity.ShouldBe(Activity.Recovering);
    }

    [Test]
    public void OnlyOneFightCanBeUnderWay()
    {
        GameRig rig = Settled(12);
        List<int> team = Fighters(rig);
        IMissionBoard board = rig.Get<IMissionBoard>();
        Site park = board.Targets(MissionKind.Ambush)[0];

        board.Launch(MissionKind.Ambush, park.Id, team).ShouldBeNull();
        // Enough left over that only the fight already planned stands in the way.
        foreach (Person person in rig.State.People.Where(person => !person.IsProphet && !person.IsFollower).Take(10).ToList())
        {
            rig.Get<IFlock>().Join(person);
        }

        rig.Cult.Supplies = 100;
        board.Refusal(MissionKind.Ambush).ShouldBe("Your people are already on their way to a fight.");
        board.Refusal(MissionKind.StormPrecinct).ShouldBe("Your people are already on their way to a fight.");
    }

    [Test]
    public void PatrolsStayInHalfADayAfterAnAmbush()
    {
        GameRig rig = Settled(12);
        IMissionBoard board = rig.Get<IMissionBoard>();
        foreach (Person person in rig.State.People.Where(person => !person.IsProphet && !person.IsFollower).Take(10).ToList())
        {
            rig.Get<IFlock>().Join(person);
        }

        rig.Cult.Supplies = 100;
        board.Refusal(MissionKind.Ambush).ShouldBeNull();

        rig.Get<IMissionOutcomes>().Apply(new Mission { Kind = MissionKind.Ambush, Site = board.Targets(MissionKind.Ambush)[0].Id, Members = [0] }, true);

        board.Refusal(MissionKind.Ambush).ShouldNotBeNull().ShouldContain("12 more hours");
        rig.State.Minutes += 12 * 60;
        board.Refusal(MissionKind.Ambush).ShouldBeNull();
    }

    [Test]
    public void ATeamArrivingDuringARaidWaitsForItToEnd()
    {
        GameRig rig = Settled(12);
        List<int> team = Fighters(rig);
        Person defender = Follower(rig);
        IMissionBoard board = rig.Get<IMissionBoard>();
        Site park = board.Targets(MissionKind.Ambush)[0];
        board.Launch(MissionKind.Ambush, park.Id, team).ShouldBeNull();
        rig.Get<IBattlefield>().Start(0, rig.Get<IHeadquarters>().Base.Id, [defender.Id], 3, 0);
        foreach (Person member in team.Select(id => rig.State.People[id]))
        {
            member.Path.Clear();
            member.At = park.Id;
            member.Goal = park.Id;
        }

        board.Update(1);

        rig.State.Missions.ShouldHaveSingleItem().Phase.ShouldBe(MissionPhase.Gathering);
        rig.State.Skirmishes.Count.ShouldBe(1);

        rig.State.Skirmishes.Clear();
        board.Update(1);

        rig.State.Missions.ShouldHaveSingleItem().Phase.ShouldBe(MissionPhase.Fighting);
    }

    [Test]
    public void WhatIsDoneWhilePausedCountsAtOnce()
    {
        GameRig rig = new();
        rig.Cult.Reputation = 16;
        rig.Get<IGameClock>().Speed = 0;
        double minutes = rig.State.Minutes;

        rig.Get<ISimulation>().Tick(0.1);

        rig.Cult.ReputationLevel.ShouldBe(2);
        rig.State.Minutes.ShouldBe(minutes);
    }

    [Test]
    public void APlatePassedLateLeavesTheNextEveningOpen()
    {
        GameRig rig = Settled(5);
        Follower(rig);
        IMissionBoard board = rig.Get<IMissionBoard>();
        rig.State.Minutes = (23 * 60) + 30;

        board.Order(MissionKind.Collection).ShouldBeNull();
        rig.Run(60);

        board.Refusal(MissionKind.Collection).ShouldBe("The plate has gone round today.");
        rig.State.Minutes = 1440 + (18 * 60);
        board.Refusal(MissionKind.Collection).ShouldNotBe("The plate has gone round today.");
    }

    [Test]
    public void APlateCalledBackHasNotGoneRound()
    {
        GameRig rig = Settled(5);
        Follower(rig);
        IMissionBoard board = rig.Get<IMissionBoard>();
        rig.State.Minutes = 18 * 60;
        board.Order(MissionKind.Collection).ShouldBeNull();

        board.Recall(rig.State.Missions[0]);

        board.Refusal(MissionKind.Collection).ShouldBeNull();
    }

    [Test]
    public void APlanTellsWhatItCostsAndHowMuchNoticeItDraws()
    {
        MissionCatalog catalog = new();

        catalog.Get(MissionKind.BankJob).Notice().ShouldBe($"Draws 30{Icon.Heat.Glyph}, twice that if it fails.");
        catalog.Get(MissionKind.Ambush).Notice().ShouldBe($"Draws 10{Icon.Heat.Glyph}.");
        catalog.Get(MissionKind.Collection).Notice().ShouldBeEmpty();
        catalog.Get(MissionKind.Vigil).Price(10).ShouldBe($"Costs 10{Icon.Funds.Glyph}, 3{Icon.Supplies.Glyph}");
        catalog.Get(MissionKind.Collection).Price(0).ShouldBeEmpty();
    }

    [Test]
    public void NoVeilIsDrawnWhenNobodyIsLooking()
    {
        GameRig rig = Settled(9);
        rig.Cult.DarkLevel = 1;
        rig.Cult.Essence = 50;
        ISorcery sorcery = rig.Get<ISorcery>();

        sorcery.Refusal(SpellKind.Veil).ShouldBe("Nobody is looking your way.");
        rig.Cult.Heat = 10;
        sorcery.Refusal(SpellKind.Veil).ShouldBeNull();
    }

    [Test]
    public void EveryPlaceInAFightingLineCanBeReached()
    {
        GameRig rig = Settled(12);
        TownMap town = rig.Session.Town;
        IBattlefield battlefield = rig.Get<IBattlefield>();
        IMissionBoard board = rig.Get<IMissionBoard>();
        // The gas station stands close against a house.
        IEnumerable<Site> grounds = board.Targets(MissionKind.Ambush).Concat(board.Targets(MissionKind.StormPrecinct)).Append(rig.Get<IHeadquarters>().Base);

        foreach (Site site in grounds)
        {
            Enumerable.Range(0, 14).ShouldAllBe(index => town.Walkable(GridCell.At(battlefield.Line(site.Id, index))), site.Name);
        }
    }

    [Test]
    public void AFollowerWhoseWalkWasLostDoesNotStandInTheStreet()
    {
        GameRig rig = Settled(5);
        Person follower = Follower(rig);
        rig.Get<IDuties>().Assign(follower, DutyKind.Print);
        rig.Cult.Pamphlets = 60;
        follower.Path.Clear();
        (follower.At, follower.Goal) = (-1, -1);

        rig.Run(1);

        follower.Goal.ShouldBe(rig.Session.Town.Lodging(follower, rig.Cult.SanctumLevel));
    }

    [Test]
    public void AWalkBrokenOffIsNotRemembered()
    {
        GameRig rig = Settled(5);
        Person prophet = rig.State.Prophet;
        rig.Get<ITownLife>().Send(prophet, rig.Session.Town.First(SiteKind.Cemetery).Id, Activity.Waiting);
        prophet.Bound.ShouldNotBeNull();

        prophet.Path.Clear();
        rig.Run(1);

        prophet.Bound.ShouldBeNull();
    }

    [Test]
    public void ARaidBreakingOutInAFastForwardIsWatchedFromItsFirstMoment()
    {
        GameRig rig = Settled(10);
        Follower(rig);
        rig.Cult.Relics.Add(Relic.BlackCodex);
        rig.Cult.Heat = 90;
        rig.State.NextHappening = 1e12;
        rig.State.Minutes = (3 * 1440) + (21 * 60) - 0.1;
        IGameClock clock = rig.Get<IGameClock>();
        clock.Speed = clock.Fastest;

        rig.Get<ISimulation>().Tick(1.0 / 60);

        rig.Get<IBattlefield>().Current.ShouldNotBeNull().Elapsed.ShouldBeLessThan(0.1);
    }

    [Test]
    public void SomebodyWhoLeavesMidFightIsNotPunishedForIt()
    {
        GameRig rig = Settled(12);
        Person deserter = Follower(rig);
        rig.Get<IBattlefield>().Start(0, rig.Get<IHeadquarters>().Base.Id, [deserter.Id], 6, 0);
        rig.Get<IFlock>().Lose(deserter, "Gone.");

        for (int turn = 0; turn < 600 && rig.Get<IBattlefield>().Current is not null; turn++)
        {
            rig.Run(2);
        }

        rig.Get<IBattlefield>().Current.ShouldBeNull();
        deserter.JailedUntil.ShouldBe(0);
        deserter.HurtUntil.ShouldBe(0);
    }

    private GameRig Settled(int level)
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = level;
        rig.Cult.SanctumLevel = 2;
        rig.Cult.Funds = 500;
        rig.Cult.Supplies = 50;
        rig.State.Minutes = 9 * 60;
        return rig;
    }

    private Person Follower(GameRig rig)
    {
        Person person = rig.State.People.First(person => !person.IsFollower && person.Role is Role.Drifter or Role.Student);
        rig.Get<IFlock>().Join(person);
        return person;
    }

    private List<int> Fighters(GameRig rig)
        => [.. Enumerable.Range(0, 3).Select(_ => Follower(rig).Id)];
}
