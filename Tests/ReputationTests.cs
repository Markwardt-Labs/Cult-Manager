namespace Markwardt.CultManager;

internal sealed class ReputationTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IReputation reputation = null!;
    private IProgression progression = null!;
    private IReputationCatalog levels = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        reputation = rig.Get<IReputation>();
        progression = rig.Get<IProgression>();
        levels = rig.Get<IReputationCatalog>();
    }

    [Test]
    public void EachDeedAndFeatureBelongsToOneLevel()
    {
        levels.All.Select(step => step.Level).ShouldBe(Enumerable.Range(1, 12));
        levels.All.SelectMany(step => step.Sources).Select(source => source.Deed).ShouldBe(Enum.GetValues<Deed>(), ignoreOrder: true);
        levels.All.SelectMany(step => step.Reveals).ShouldBe(Enum.GetValues<Feature>(), ignoreOrder: true);
    }

    [Test]
    public void OnlyThisLevelsDeedsCount()
    {
        reputation.Earn(Deed.Beg);
        reputation.Earn(Deed.Treat);
        rig.Cult.Reputation.ShouldBe(2);

        rig.Cult.ReputationLevel = 2;
        reputation.Earn(Deed.Beg);
        reputation.Earn(Deed.Treat);
        rig.Cult.Reputation.ShouldBe(6);
    }

    [Test]
    public void FillingALevelRisesToTheNextFromNothing()
    {
        rig.Cult.Reputation = 15;
        progression.Check();
        rig.Cult.ReputationLevel.ShouldBe(1);

        reputation.Earn(Deed.Introduction);
        rig.Cult.Reputation.ShouldBe(16);
        progression.Check();

        rig.Cult.ReputationLevel.ShouldBe(2);
        rig.Cult.Reputation.ShouldBe(0);
        reputation.Worth(Deed.Introduction).ShouldBe(0);
    }

    [Test]
    public void AnHourOfBeggingIsADeed()
    {
        rig.State.Minutes = 12 * 60;
        rig.State.NextHappening = 1e12;
        rig.Get<IDuties>().Assign(rig.State.Prophet, DutyKind.Beg);

        rig.Run(4 * 60);

        rig.Cult.Reputation.ShouldBeGreaterThan(0);
    }

    [Test]
    public void AJobThatGoesWellIsADeed()
    {
        rig.Cult.ReputationLevel = 6;
        Mission job = new() { Id = 1, Kind = MissionKind.Burglary, Site = rig.Session.Town.First(SiteKind.House1).Id, Members = [0] };

        rig.Get<IMissionOutcomes>().Apply(job, false);
        rig.Cult.Reputation.ShouldBe(0);
        rig.Get<IMissionOutcomes>().Apply(job, true);

        rig.Cult.Reputation.ShouldBe(40);
    }

    [Test]
    public void FillingTheLastLevelTakesTheTown()
    {
        rig.Get<IFlock>().Join(rig.State.People.First(person => person.Role == Role.Drifter));
        rig.Cult.ReputationLevel = 12;

        reputation.Earn(Deed.FinalRite);
        rig.Cult.Reputation.ShouldBe(2000);
        progression.Check();

        rig.State.Finished.ShouldBeTrue();
        rig.State.FinishedFaithful.ShouldBe(1);
    }
}
