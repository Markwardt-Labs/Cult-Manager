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
            people.ShouldAllBe(person => person.Home < city.Sites.Count && (person.Home >= 0 || person.Role == Role.Drifter));
            people.Count(person => person.Role == Role.Drifter).ShouldBeGreaterThan(5 * rig.State.People.Count(person => person.Role == Role.Drifter));
        }
    }

    /// <summary>
    /// The central square has market bays that nobody walks through, as the valley's has.
    /// </summary>
    [Test]
    public void TheCentralSquareHasMarketBays()
    {
        foreach (int seed in new[] { 1, 77 })
        {
            TownMap city = rig.Get<ICityPlanner>().Plan(seed);
            Site square = city.First(SiteKind.TownSquare);

            city.Pitches.Count.ShouldBeGreaterThan(1, $"seed {seed}");
            foreach (GridRegion pitch in city.Pitches)
            {
                city.Walkable(new GridCell(pitch.X, pitch.Y)).ShouldBeFalse();
                city.SiteAt(new GridCell(pitch.X, pitch.Y)).ShouldBe(square);
            }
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

    /// <summary>
    /// The city is packed with towers that dwarf the town's buildings: one large building where the town has a small one.
    /// </summary>
    [Test]
    public void TheCityIsPackedWithLargeTowers()
    {
        ISiteCatalog catalog = rig.Get<ISiteCatalog>();
        TownMap city = rig.Get<ICityPlanner>().Plan(1234);
        city.AllOf(SiteKind.Clinic).Count().ShouldBe(1);
        city.AllOf(SiteKind.Clinic).Single().Name.ShouldBe("General Hospital");
        foreach (Site site in city.Sites.Where(site => !site.Type.Outdoor && site.Kind != SiteKind.Headquarters))
        {
            site.Type.Metropolitan.ShouldBeTrue(site.Name);
            SiteType small = catalog.Get(site.Kind);
            (site.Type.Width * site.Type.Depth).ShouldBeGreaterThan(small.Width * small.Depth, site.Name);
        }

        int footprints = city.Sites.Where(site => !site.Type.Outdoor).Sum(site => site.Type.Width * site.Type.Depth);
        int blocks = 36 * 38 * 30;
        footprints.ShouldBeGreaterThan(blocks / 2);
        city.Sites.Where(site => site.Kind == SiteKind.Apartments).ShouldAllBe(site => site.Type.Storeys >= 4);
    }

    /// <summary>
    /// The streets of the city are wider, with more lanes, than the valley's, and nothing is left out in the middle of them.
    /// </summary>
    [Test]
    public void CityStreetsHaveMoreLanesThanTheTowns()
    {
        TownMap city = rig.Get<ICityPlanner>().Plan(1234);
        city.Streets.Max(street => street.LanesEachWay).ShouldBe(3);
        city.Streets.ShouldAllBe(street => street.LanesEachWay >= 2 && street.Walk >= 3);
        rig.Session.Town.Streets.Max(street => street.LanesEachWay).ShouldBe(2);
        city.Streets.Min(street => street.Width).ShouldBeGreaterThan(rig.Session.Town.Streets.Max(street => street.Width));
    }

    /// <summary>
    /// The city is littered: rubbish and bins stand about its pavements and alleys.
    /// </summary>
    [Test]
    public void TheCityIsLittered()
    {
        TownMap city = rig.Get<ICityPlanner>().Plan(1234);
        PropKind[] mess = [PropKind.Litter, PropKind.GarbagePile, PropKind.TrashBags, PropKind.OverflowingBin];
        city.Props.Count(prop => mess.Contains(prop.Kind)).ShouldBeGreaterThan(150);
    }
}
