namespace Markwardt.CultManager;

internal sealed class RulesTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void ThereAreTwentySixStagesInFourActs()
    {
        StageCatalog stages = new();

        stages.All.Select(stage => stage.Number).ShouldBe(Enumerable.Range(1, 26));
        stages.All.Select(stage => stage.Act).Distinct().ShouldBe([1, 2, 3, 4]);
    }

    [Test]
    public void EveryFeatureIsRevealedExactlyOnce()
        => new StageCatalog().All.SelectMany(stage => stage.Reveals).ShouldBe(Enum.GetValues<Feature>(), ignoreOrder: true);

    [Test]
    public void ANewGameShowsAlmostNothing()
    {
        GameRig rig = new();
        IUnlocks unlocks = rig.Get<IUnlocks>();

        // The time controls alone are there from the start: a day is long.
        Enum.GetValues<Feature>().Where(unlocks.Has).ShouldBe([Feature.Speed]);
        rig.Cult.Money.ShouldBe(0);
        rig.State.Prophet.Home.ShouldBe(rig.Session.Town.First(SiteKind.Park).Id);
        new MissionCatalog().All.Where(mission => mission.Stage <= 1).Select(mission => mission.Kind).ShouldBe([MissionKind.Beg]);
    }

    [Test]
    public void EveryMissionKindIsDefined()
        => new MissionCatalog().All.Select(mission => mission.Kind).ShouldBe(Enum.GetValues<MissionKind>(), ignoreOrder: true);

    [Test]
    public void BeggingBringsInMoney()
    {
        GameRig rig = new();

        rig.Get<IMissionBoard>().Order(MissionKind.Beg).ShouldBeNull();
        rig.Run(600);

        rig.Cult.Count(Counter.Begs).ShouldBe(1);
        rig.Cult.Money.ShouldBeGreaterThan(0);
        rig.State.Prophet.Mission.ShouldBe(0);
    }

    [Test]
    public void TalkingLearnsWhoSomebodyIs()
    {
        GameRig rig = new();
        rig.Cult.Stage = 2;
        Person drifter = rig.State.People.First(person => person.Role == Role.Drifter);

        rig.Get<IMissionBoard>().Order(MissionKind.Talk, -1, drifter.Id).ShouldBeNull();
        rig.Run(900);

        drifter.Known.ShouldBeTrue();
        drifter.Confidence.ShouldBeGreaterThan(0);
        rig.Cult.Count(Counter.Talks).ShouldBe(1);
    }

    [Test]
    public void AGatheringNeedsSomebodyToCome()
    {
        GameRig rig = new();
        rig.Cult.Stage = 10;
        rig.Cult.Money = 100;
        rig.Cult.Supplies = 20;
        rig.State.Minutes = 18 * 60;
        IMissionBoard board = rig.Get<IMissionBoard>();
        board.Refusal(MissionKind.Meeting).ShouldNotBeNull();
        board.Refusal(MissionKind.Vigil).ShouldNotBeNull();

        Person drifter = rig.State.People.First(person => person.Role == Role.Drifter);
        drifter.Known = true;
        drifter.Confidence = 80;
        drifter.Activity = Activity.Relaxing;

        board.Refusal(MissionKind.Meeting).ShouldBeNull();
        board.Refusal(MissionKind.Vigil).ShouldBeNull();
    }

    [Test]
    public void ACampaignEndsWithItsLastVoice()
    {
        GameRig rig = new();
        rig.Cult.Campaign = Campaign.Hope;

        rig.Get<IDailyRound>().Hour();

        rig.Cult.Campaign.ShouldBe(Campaign.None);
    }

    [Test]
    public void MendingNeedsSomebodyHurt()
    {
        GameRig rig = new();
        rig.Cult.DarkLevel = 2;
        rig.Cult.Essence = 100;

        rig.Get<ISorcery>().Refusal(SpellKind.Mend).ShouldNotBeNull();
    }

    [Test]
    public void LaunchingPaysTheCostAndBusiesTheTeam()
    {
        GameRig rig = Pamphleteer();
        IMissionBoard board = rig.Get<IMissionBoard>();

        string? refusal = board.Launch(MissionKind.Pamphlets, rig.Session.Town.First(SiteKind.TownSquare).Id, -1, [0]);

        refusal.ShouldBeNull();
        rig.Cult.Pamphlets.ShouldBe(10);
        rig.State.Prophet.Mission.ShouldNotBe(0);
        board.Launch(MissionKind.Pamphlets, rig.Session.Town.First(SiteKind.Park).Id, -1, [0]).ShouldNotBeNull();
    }

    [Test]
    public void LaterMissionsAreNotYetLearned()
        => new GameRig().Get<IMissionBoard>().Refusal(MissionKind.BankJob).ShouldNotBeNull();

    [Test]
    public void APamphletRunFinishesAndCounts()
    {
        GameRig rig = Pamphleteer();
        rig.Get<IMissionBoard>().Launch(MissionKind.Pamphlets, rig.Session.Town.First(SiteKind.TownSquare).Id, -1, [0]);

        rig.Run(900);

        rig.Cult.Count(Counter.PamphletRuns).ShouldBe(1);
        rig.State.Missions.ShouldBeEmpty();
        rig.State.Prophet.Mission.ShouldBe(0);
    }

    [Test]
    public void RecallingFreesTheTeam()
    {
        GameRig rig = Pamphleteer();
        IMissionBoard board = rig.Get<IMissionBoard>();
        board.Launch(MissionKind.Pamphlets, rig.Session.Town.First(SiteKind.TownSquare).Id, -1, [0]);

        board.Recall(rig.State.Missions[0]);

        rig.State.Missions.ShouldBeEmpty();
        rig.State.Prophet.Mission.ShouldBe(0);
    }

    [Test]
    public void MetObjectivesAdvanceTheStage()
    {
        GameRig rig = new();
        rig.Cult.Tally(Counter.Begs);
        rig.Cult.Tally(Counter.Begs);
        rig.Cult.Money = 8;

        rig.Get<IProgression>().Check();

        rig.Cult.Stage.ShouldBe(2);
        rig.Get<IUnlocks>().Has(Feature.Prospects).ShouldBeTrue();
    }

    [Test]
    public void ConvertedOfficialsCountAsHeld()
    {
        GameRig rig = new();
        rig.Cult.Stage = 22;
        foreach (Person official in rig.State.People.Where(person => person.Role is Role.Mayor or Role.Councillor))
        {
            official.IsFollower = true;
        }

        rig.Get<IProgression>().Check();

        rig.Cult.Stage.ShouldBe(23);
    }

    [Test]
    public void MovingUpRaisesTheCap()
    {
        GameRig rig = new();
        rig.Cult.Stage = 5;
        rig.Cult.Money = 100;

        rig.Get<IHeadquarters>().Expand().ShouldBeTrue();

        rig.Get<IFlock>().Capacity.ShouldBe(3);
        rig.Cult.Money.ShouldBe(70);
        rig.State.Prophet.Home.ShouldBe(rig.Session.Town.First(SiteKind.Motel).Id);
        rig.Get<IHeadquarters>().Expand().ShouldBeFalse();
    }

    [Test]
    public void SpellsNeedDepth()
    {
        GameRig rig = new();
        rig.Cult.Essence = 100;
        ISorcery sorcery = rig.Get<ISorcery>();
        sorcery.Refusal(SpellKind.Veil).ShouldNotBeNull();

        rig.Cult.DarkLevel = 1;
        rig.Cult.Heat = 50;

        sorcery.Cast(SpellKind.Veil).ShouldBeTrue();
        rig.Cult.Heat.ShouldBe(30);
        rig.Cult.Essence.ShouldBe(85);
        sorcery.Refusal(SpellKind.Veil).ShouldNotBeNull();
        sorcery.Refusal(SpellKind.Hex).ShouldNotBeNull();
    }

    [Test]
    public void TheTownGoesAboutItsDay()
    {
        GameRig rig = new();

        rig.Run(300);
        int atWork = rig.State.People.Count(person => person.Work >= 0 && person.Goal == person.Work);
        rig.Run((1440 * 2) + (3 * 60) - rig.State.Minutes);
        int atHome = rig.State.People.Count(person => !person.IsProphet && person.Goal == person.Home);

        atWork.ShouldBeGreaterThan(30);
        atHome.ShouldBeGreaterThan(rig.State.People.Count * 3 / 4);
    }

    private GameRig Pamphleteer()
    {
        GameRig rig = new();
        rig.Cult.Stage = 7;
        rig.Cult.Pamphlets = 20;
        return rig;
    }
}
