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
    public void EveryDeedCountsSomewhereAndEachFeatureOpensOnce()
    {
        levels.All.Select(step => step.Level).ShouldBe(Enumerable.Range(1, 23));
        levels.All.SelectMany(step => step.Sources).Select(source => source.Deed).Distinct().ShouldBe(Enum.GetValues<Deed>(), ignoreOrder: true);
        levels.All.ShouldAllBe(step => step.Sources.Select(source => source.Deed).Distinct().Count() == step.Sources.Count);
        levels.All.SelectMany(step => step.Reveals).ShouldBe(Enum.GetValues<Feature>(), ignoreOrder: true);
        levels.All.Where(step => step.Reveals.Contains(Feature.World)).Select(step => step.Level).ShouldBe([levels.Valley + 1]);
    }

    [Test]
    public void OnlyThisLevelsDeedsCount()
    {
        reputation.Earn(Deed.Discovery);
        reputation.Earn(Deed.Convert);
        rig.Cult.Reputation.ShouldBe(4);

        rig.Cult.ReputationLevel = 2;
        reputation.Earn(Deed.Discovery);
        reputation.Earn(Deed.Convert);
        rig.Cult.Reputation.ShouldBe(20);
    }

    [Test]
    public void FillingALevelRisesToTheNextFromNothing()
    {
        rig.Cult.Reputation = 12;
        progression.Check();
        rig.Cult.ReputationLevel.ShouldBe(1);

        reputation.Earn(Deed.Discovery);
        rig.Cult.Reputation.ShouldBe(16);
        progression.Check();

        rig.Cult.ReputationLevel.ShouldBe(2);
        rig.Cult.Reputation.ShouldBe(0);
        reputation.Worth(Deed.Discovery).ShouldBe(0);
    }

    [Test]
    public void EverydayWorkEarnsNothing()
    {
        rig.State.Minutes = 12 * 60;
        rig.State.NextHappening = 1e12;
        rig.Get<IDuties>().Assign(rig.State.Prophet, DutyKind.Beg);

        rig.Run(4 * 60);

        rig.Cult.Count(Counter.Begs).ShouldBeGreaterThan(0);
        rig.Cult.Reputation.ShouldBe(0);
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
    public void MovingIntoTheHomeALevelOffersIsADeed()
    {
        rig.Cult.ReputationLevel = 3;
        rig.Cult.Funds = 1000;
        reputation.Exhausted(Deed.MoveIn).ShouldBeFalse();

        rig.Get<IHeadquarters>().Expand().ShouldBeTrue();

        rig.Cult.Reputation.ShouldBe(30);
        reputation.Exhausted(Deed.MoveIn).ShouldBeTrue();
    }

    [Test]
    public void OnlyOneOffDeedsAreToldNotToRepeat()
    {
        reputation.Repeats(Deed.Convert).ShouldBeTrue();
        reputation.Repeats(Deed.Meeting).ShouldBeTrue();
        reputation.Repeats(Deed.MoveIn).ShouldBeFalse();
        reputation.Repeats(Deed.FinalRite).ShouldBeFalse();
    }

    [Test]
    public void StormingThePrecinctIsUsedUpOnceItsHeadFollows()
    {
        rig.Cult.ReputationLevel = 10;
        reputation.Exhausted(Deed.StormPrecinct).ShouldBeFalse();
        Person chief = rig.State.People.First(person => person.Owns == rig.Session.Town.First(SiteKind.PoliceStation).Id);

        rig.Get<IFlock>().Join(chief);

        reputation.Exhausted(Deed.StormPrecinct).ShouldBeTrue();
    }

    [Test]
    public void StormingThePrecinctEarnsNameOnlyTheFirstTime()
    {
        rig.Cult.ReputationLevel = 10;
        IMissionOutcomes outcomes = rig.Get<IMissionOutcomes>();
        Mission storm = new() { Kind = MissionKind.StormPrecinct, Site = rig.Session.Town.First(SiteKind.PoliceStation).Id, Members = [0] };

        outcomes.Apply(storm, true);
        int first = rig.State.Points;
        outcomes.Apply(storm, true);

        first.ShouldBe(reputation.Worth(Deed.StormPrecinct));
        rig.State.Points.ShouldBe(first);
        reputation.Exhausted(Deed.StormPrecinct).ShouldBeTrue();
    }

    [Test]
    public void WinningOverWhoeverHeadsABusinessIsADeed()
    {
        rig.Cult.ReputationLevel = 7;

        rig.Get<IFlock>().Join(rig.State.People.First(person => person.Owns >= 0));

        rig.Cult.Reputation.ShouldBe(120);
    }

    [Test]
    public void FillingTheLastTownLevelIsAnotherLevelOfTheClimb()
    {
        rig.Cult.ReputationLevel = 12;

        reputation.Earn(Deed.FinalRite);
        rig.Cult.Reputation.ShouldBe(2000);
        progression.Check();

        rig.State.Finished.ShouldBeFalse();
        rig.Cult.ReputationLevel.ShouldBe(13);
        rig.Cult.Reputation.ShouldBe(0);
        levels.Step(13).Title.ShouldBe("Lord of Pine Valley");
        rig.News.ShouldContain(item => item.Tone == Tone.Omen && item.Text.Contains("Level 13"));
    }

    [Test]
    public void FillingTheLastLevelOfTheCityEndsTheClimb()
    {
        rig.Get<IFlock>().Join(rig.State.People.First(person => person.Role == Role.Drifter));
        rig.Cult.ReputationLevel = levels.All.Count;

        reputation.Earn(Deed.Purge);
        progression.Check();

        rig.State.Finished.ShouldBeTrue();
        rig.State.FinishedFaithful.ShouldBe(1);
        rig.News.ShouldContain(item => item.Tone == Tone.Omen && item.Text.Contains("is yours"));
        rig.State.Summary.ShouldContain("city taken, 1 faithful");
    }
}
