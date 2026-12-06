namespace Markwardt.CultManager;

internal sealed class MissionOddsTests(Node testScene) : TestClass(testScene)
{
    private readonly MissionCatalog catalog = new();
    private FakeSession session = null!;
    private Mock<ICrowds> crowds = null!;
    private FakeWeather weather = null!;
    private MissionOdds odds = null!;

    [Setup]
    public void Setup()
    {
        session = new FakeSession(new GameState { People = [new Person { Id = 0, Name = "P", Role = Role.Prophet, Home = 0, Skills = [4, 2, 2, 1] }] });
        crowds = new Mock<ICrowds>();
        crowds.Setup(c => c.Inside(The<int>.IsAnyValue)).Returns(() => []);
        crowds.Setup(c => c.Near(The<int>.IsAnyValue)).Returns(() => []);
        Mock<IHoldings> holdings = new Mock<IHoldings>();
        Mock<IPoliceWork> police = new Mock<IPoliceWork>();
        police.Setup(p => p.Watchful).Returns(50);
        weather = new FakeWeather();
        odds = new MissionOdds(session, crowds.Object, holdings.Object, weather, police.Object);
    }

    [Test]
    public void AnElectionTurnsOnTheTownAndIsNeverAGivenForOfficialsAlone()
    {
        Person voter = new() { Id = 1, Name = "V", Role = Role.Retiree, Home = 0, Opinion = 30 };
        Person mayor = new() { Id = 2, Name = "M", Role = Role.Mayor, Home = 0, Opinion = 30 };
        session.State.People.AddRange([voter, mayor]);
        session.State.Cult.Blackmailed.Add(mayor.Id);
        int cold = odds.Estimate(catalog.Get(MissionKind.Election), 0, [0]).Percent;

        voter.Opinion = mayor.Opinion = 70;
        int warm = odds.Estimate(catalog.Get(MissionKind.Election), 0, [0]).Percent;

        cold.ShouldBeLessThan(10);
        warm.ShouldBeInRange(60, 85);
    }

    [Test]
    public void AnEmptyHouseIsEasierToRob()
    {
        int house = session.Town.First(SiteKind.House1).Id;
        int empty = odds.Estimate(catalog.Get(MissionKind.Burglary), house, [0]).Percent;
        crowds.Setup(c => c.Inside(The<int>.IsAnyValue)).Returns(() => [new Person { Id = 1, Name = "R", Role = Role.Retiree, Home = house }]);

        int occupied = odds.Estimate(catalog.Get(MissionKind.Burglary), house, [0]).Percent;

        empty.ShouldBeGreaterThan(occupied);
    }

    [Test]
    public void RainAndFogHelpThieves()
    {
        int shop = session.Town.First(SiteKind.House1).Id;
        int dry = odds.Estimate(catalog.Get(MissionKind.Burglary), shop, [0]).Percent;
        int billboard = odds.Estimate(catalog.Get(MissionKind.RaiseBillboard), shop, [0]).Percent;

        weather.Now = Sky.Rain;
        odds.Estimate(catalog.Get(MissionKind.Burglary), shop, [0]).Percent.ShouldBe(dry + 8);
        weather.Now = Sky.Fog;
        odds.Estimate(catalog.Get(MissionKind.Burglary), shop, [0]).Percent.ShouldBe(dry + 12);
        odds.Estimate(catalog.Get(MissionKind.RaiseBillboard), shop, [0]).Percent.ShouldBe(billboard);
    }

    [Test]
    public void CertainMissionsAreCertain()
        => odds.Estimate(catalog.Get(MissionKind.Meeting), 0, [0]).Percent.ShouldBe(100);

    [Test]
    public void TheNightHidesThieves()
    {
        int shop = session.Town.First(SiteKind.Supermarket).Id;
        int day = odds.Estimate(catalog.Get(MissionKind.Burglary), shop, [0]).Percent;
        session.State.Minutes = 23 * 60;

        int night = odds.Estimate(catalog.Get(MissionKind.Burglary), shop, [0]).Percent;

        night.ShouldBeGreaterThan(day);
    }
}
