namespace Markwardt.CultManager;

/// <summary>
/// Tests for the shape of the city map and the people in it.
/// </summary>
internal sealed class CityLayoutTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;

    /// <summary>
    /// Sets up a rig whose city can be planned and populated.
    /// </summary>
    [Setup]
    public void Setup()
        => rig = new GameRig();

    /// <summary>
    /// The playable middle of the city is double the valley and holds far more people, whatever the seed.
    /// </summary>
    [Test]
    public void TheCityIsTwiceTheValleyWithManyMorePeople()
    {
        TownMap valley = rig.Session.Town;
        foreach (int seed in new[] { 1, 77, 9001 })
        {
            TownMap city = rig.Get<ICityPlanner>().Plan(seed);
            (city.Playable.Width * city.Playable.Height).ShouldBeGreaterThanOrEqualTo(2 * valley.Width * valley.Height);
            city.Quarters.Count.ShouldBe(9);
            city.Quarters.ShouldAllBe(quarter => quarter.Seat >= 0);
            List<Person> people = rig.Get<IPopulationBuilder>().Populate(city, seed);
            people.Count.ShouldBeGreaterThan(3 * rig.State.People.Count);
            people.ShouldAllBe(person => person.Home >= 0 && person.Home < city.Sites.Count);
        }
    }

    /// <summary>
    /// Everything that can be picked stands inside the playable middle, and what only stands for looks stands outside it.
    /// </summary>
    [Test]
    public void BuildingsAreChosenInsideAndOnlyBackdropsOutside()
    {
        TownMap city = rig.Get<ICityPlanner>().Plan(1234);
        city.Sites.ShouldAllBe(site => city.Playable.Contains(site.Origin) && city.Playable.Contains(site.Entrance));
        city.Backdrops.Count.ShouldBeGreaterThan(20);
        city.Backdrops.ShouldAllBe(backdrop => !city.Playable.Contains(backdrop.Origin));
        city.Sites.ShouldAllBe(site => city.QuarterOf(site) >= 0);
    }

    /// <summary>
    /// The same seed makes the same city.
    /// </summary>
    [Test]
    public void TheCityIsTheSameForTheSameSeed()
    {
        TownMap first = rig.Get<ICityPlanner>().Plan(5);
        TownMap second = rig.Get<ICityPlanner>().Plan(5);
        first.Sites.Select(site => (site.Kind, site.Origin, site.Name)).ShouldBe(second.Sites.Select(site => (site.Kind, site.Origin, site.Name)));
    }
}
