namespace Markwardt.CultManager;

internal sealed class EdgeCaseTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void SomebodyDefendingTheDoorCannotBeSentOnAnErrand()
    {
        GameRig rig = Settled(9);
        Person defender = Follower(rig);
        Person idle = Follower(rig);
        rig.Get<IBattlefield>().Start(0, rig.Get<IHeadquarters>().Base.Id, [defender.Id], 3, 0);

        rig.Get<IFlock>().Free(defender).ShouldBeFalse();
        rig.Get<IFlock>().Free(idle).ShouldBeTrue();
        rig.Get<IMissionBoard>().Volunteer(MissionKind.Beg).ShouldBe(idle.Id);

        rig.State.Skirmishes.Clear();

        rig.Get<IFlock>().Free(defender).ShouldBeTrue();
    }

    [Test]
    public void ABusinessThatJoinsStopsPayingForProtection()
    {
        GameRig rig = Settled(14);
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
        GameRig rig = Settled(8);
        rig.Cult.SanctumLevel = 4;
        foreach (Person person in rig.State.People.Where(person => !person.IsProphet).Take(30))
        {
            person.Known = true;
            person.Confidence = 20;
            person.Activity = Activity.Waiting;
        }

        IMissionBoard board = rig.Get<IMissionBoard>();

        board.Expected(MissionKind.Meeting, 1).ShouldBe(8);
        board.Expected(MissionKind.Meeting, 3).ShouldBe(12);
        board.Expected(MissionKind.Beg, 1).ShouldBe(0);
    }

    [Test]
    public void OnlyOneFightCanBeUnderWay()
    {
        GameRig rig = Settled(26);
        List<int> team = Fighters(rig);
        IMissionBoard board = rig.Get<IMissionBoard>();
        Site park = board.Targets(MissionKind.Ambush)[0];

        board.Launch(MissionKind.Ambush, park.Id, -1, team).ShouldBeNull();
        // Enough left over that only the fight already planned stands in the way.
        foreach (Person person in rig.State.People.Where(person => !person.IsProphet && !person.IsFollower).Take(10).ToList())
        {
            rig.Get<IFlock>().Join(person);
        }

        board.Refusal(MissionKind.Ambush).ShouldBe("Your people are already on their way to a fight.");
        board.Refusal(MissionKind.StormPrecinct).ShouldBe("Your people are already on their way to a fight.");
    }

    [Test]
    public void ATeamArrivingDuringARaidWaitsForItToEnd()
    {
        GameRig rig = Settled(26);
        List<int> team = Fighters(rig);
        Person defender = Follower(rig);
        IMissionBoard board = rig.Get<IMissionBoard>();
        Site park = board.Targets(MissionKind.Ambush)[0];
        board.Launch(MissionKind.Ambush, park.Id, -1, team).ShouldBeNull();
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
    public void PrintingGoesToAFollowerAndLeavesTheProphetFree()
    {
        GameRig rig = Settled(7);
        Person follower = Follower(rig);

        rig.Get<IMissionBoard>().Volunteer(MissionKind.Print).ShouldBe(follower.Id);
        rig.Get<IMissionBoard>().Volunteer(MissionKind.DoorKnocking).ShouldBe(rig.State.Prophet.Id);
    }

    [Test]
    public void WhatIsDoneWhilePausedCountsAtOnce()
    {
        GameRig rig = new();
        rig.Cult.Money = 8;
        rig.Cult.Tally(Counter.Begs);
        rig.Cult.Tally(Counter.Begs);
        rig.Get<IGameClock>().Speed = 0;
        double minutes = rig.State.Minutes;

        rig.Get<ISimulation>().Tick(0.1);

        rig.Cult.Stage.ShouldBe(2);
        rig.State.Minutes.ShouldBe(minutes);
    }

    [Test]
    public void APlatePassedLateLeavesTheNextEveningOpen()
    {
        GameRig rig = Settled(9);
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
        GameRig rig = Settled(9);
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

        catalog.Get(MissionKind.BankJob).Notice.ShouldBe("Draws 30 police attention, twice that if it fails.");
        catalog.Get(MissionKind.Ambush).Notice.ShouldBe("Draws 10 police attention.");
        catalog.Get(MissionKind.Beg).Notice.ShouldBeEmpty();
        catalog.Get(MissionKind.Vigil).Price(10).ShouldBe("Costs $10, 3 supplies");
        catalog.Get(MissionKind.Beg).Price(0).ShouldBeEmpty();
    }

    [Test]
    public void ADutyPromisesNoDepartureAfterTheLastOne()
    {
        GameRig rig = Settled(9);
        Person follower = Follower(rig);
        follower.Duty = MissionKind.Beg;
        IDuties duties = rig.Get<IDuties>();

        rig.State.Minutes = (17 * 60) + 20;
        duties.Waiting(follower).ShouldBe("Resting until morning.");

        rig.State.Minutes = (7 * 60) + 30;
        duties.Waiting(follower).ShouldBe("Setting out on the hour.");
    }

    [Test]
    public void NoVeilIsDrawnWhenNobodyIsLooking()
    {
        GameRig rig = Settled(18);
        rig.Cult.DarkLevel = 1;
        rig.Cult.Essence = 50;
        ISorcery sorcery = rig.Get<ISorcery>();

        sorcery.Refusal(SpellKind.Veil).ShouldBe("Nobody is looking your way.");
        rig.Cult.Heat = 10;
        sorcery.Refusal(SpellKind.Veil).ShouldBeNull();
    }

    private GameRig Settled(int stage)
    {
        GameRig rig = new();
        rig.Cult.Stage = stage;
        rig.Cult.SanctumLevel = 2;
        rig.Cult.Money = 500;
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
