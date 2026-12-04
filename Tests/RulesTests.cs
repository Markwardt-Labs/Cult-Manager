namespace Markwardt.CultManager;

internal sealed class RulesTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void ThereAreTwentyStagesInFourActs()
    {
        StageCatalog stages = new();

        stages.All.Select(stage => stage.Number).ShouldBe(Enumerable.Range(1, 20));
        stages.All.Select(stage => stage.Act).Distinct().ShouldBe([1, 2, 3, 4]);
    }

    [Test]
    public void EveryMissionKindIsDefined()
        => new MissionCatalog().All.Select(mission => mission.Kind).ShouldBe(Enum.GetValues<MissionKind>(), ignoreOrder: true);

    [Test]
    public void LaunchingPaysTheCostAndBusiesTheTeam()
    {
        GameRig rig = new();
        IMissionBoard board = rig.Get<IMissionBoard>();
        int pamphlets = rig.Cult.Pamphlets;

        string? refusal = board.Launch(MissionKind.Pamphlets, rig.Session.Town.First(SiteKind.TownSquare).Id, -1, [0]);

        refusal.ShouldBeNull();
        rig.Cult.Pamphlets.ShouldBe(pamphlets - 10);
        rig.State.Prophet.Mission.ShouldNotBe(0);
        board.Launch(MissionKind.Pamphlets, rig.Session.Town.First(SiteKind.Park).Id, -1, [0]).ShouldNotBeNull();
    }

    [Test]
    public void LaterMissionsAreNotYetLearned()
        => new GameRig().Get<IMissionBoard>().Refusal(MissionKind.BankJob).ShouldNotBeNull();

    [Test]
    public void APamphletRunFinishesAndCounts()
    {
        GameRig rig = new();
        rig.Get<IMissionBoard>().Launch(MissionKind.Pamphlets, rig.Session.Town.First(SiteKind.TownSquare).Id, -1, [0]);

        rig.Run(900);

        rig.Cult.Count(Counter.PamphletRuns).ShouldBe(1);
        rig.State.Missions.ShouldBeEmpty();
        rig.State.Prophet.Mission.ShouldBe(0);
    }

    [Test]
    public void RecallingFreesTheTeam()
    {
        GameRig rig = new();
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
        rig.Cult.Tally(Counter.PamphletRuns);
        rig.Cult.Tally(Counter.PamphletRuns);

        rig.Get<IProgression>().Check();

        rig.Cult.Stage.ShouldBe(2);
    }

    [Test]
    public void ConvertedOfficialsCountAsHeld()
    {
        GameRig rig = new();
        rig.Cult.Stage = 16;
        foreach (Person official in rig.State.People.Where(person => person.Role is Role.Mayor or Role.Councillor))
        {
            official.IsFollower = true;
        }

        rig.Get<IProgression>().Check();

        rig.Cult.Stage.ShouldBe(17);
    }

    [Test]
    public void ExpandingRaisesTheCap()
    {
        GameRig rig = new();
        rig.Cult.Stage = 5;
        rig.Cult.Money = 1000;
        rig.Cult.Supplies = 50;

        rig.Get<IHeadquarters>().Expand().ShouldBeTrue();

        rig.Get<IFlock>().Capacity.ShouldBe(16);
        rig.Cult.Money.ShouldBe(600);
    }

    [Test]
    public void SpellsNeedTheCodex()
    {
        GameRig rig = new();
        rig.Cult.Stage = 12;
        rig.Cult.Essence = 100;
        ISorcery sorcery = rig.Get<ISorcery>();
        sorcery.Refusal(SpellKind.Veil).ShouldNotBeNull();

        rig.Cult.Relics.Add(Relic.BlackCodex);
        rig.Cult.Heat = 50;

        sorcery.Cast(SpellKind.Veil).ShouldBeTrue();
        rig.Cult.Heat.ShouldBe(30);
        rig.Cult.Essence.ShouldBe(85);
        sorcery.Refusal(SpellKind.Veil).ShouldNotBeNull();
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
}
