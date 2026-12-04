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
        weather = new FakeWeather();
        odds = new MissionOdds(session, crowds.Object, holdings.Object, weather);
    }

    [Test]
    public void AnEmptyHouseIsEasierToRob()
    {
        int house = session.Town.First(SiteKind.House1).Id;
        int empty = odds.Estimate(catalog.Get(MissionKind.Burglary), house, -1, [0]).Percent;
        crowds.Setup(c => c.Inside(The<int>.IsAnyValue)).Returns(() => [new Person { Id = 1, Name = "R", Role = Role.Retiree, Home = house }]);

        int occupied = odds.Estimate(catalog.Get(MissionKind.Burglary), house, -1, [0]).Percent;

        empty.ShouldBeGreaterThan(occupied);
    }

    [Test]
    public void RainAndFogHelpThieves()
    {
        int shop = session.Town.First(SiteKind.Supermarket).Id;
        int dry = odds.Estimate(catalog.Get(MissionKind.Shoplift), shop, -1, [0]).Percent;
        int sermon = odds.Estimate(catalog.Get(MissionKind.Sermon), shop, -1, [0]).Percent;

        weather.Now = Sky.Rain;
        odds.Estimate(catalog.Get(MissionKind.Shoplift), shop, -1, [0]).Percent.ShouldBe(dry + 8);
        weather.Now = Sky.Fog;
        odds.Estimate(catalog.Get(MissionKind.Shoplift), shop, -1, [0]).Percent.ShouldBe(dry + 12);
        odds.Estimate(catalog.Get(MissionKind.Sermon), shop, -1, [0]).Percent.ShouldBe(sermon);
    }

    [Test]
    public void CertainMissionsAreCertain()
        => odds.Estimate(catalog.Get(MissionKind.Meeting), 0, -1, [0]).Percent.ShouldBe(100);

    [Test]
    public void TheNightHidesThieves()
    {
        int shop = session.Town.First(SiteKind.Supermarket).Id;
        int day = odds.Estimate(catalog.Get(MissionKind.Shoplift), shop, -1, [0]).Percent;
        session.State.Minutes = 23 * 60;

        int night = odds.Estimate(catalog.Get(MissionKind.Shoplift), shop, -1, [0]).Percent;

        night.ShouldBeGreaterThan(day);
    }
}
