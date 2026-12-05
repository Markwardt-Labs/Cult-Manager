namespace Markwardt.CultManager;

internal sealed class TownTests(Node testScene) : TestClass(testScene)
{
    private readonly TownPlanner planner = new(new SiteCatalog());

    [Test]
    public void SitesLieInsideTheTownAndApart()
    {
        TownMap town = planner.Plan(1);

        HashSet<GridCell> taken = [];
        foreach (Site site in town.Sites)
        {
            for (int y = 0; y < site.Type.Depth; y++)
            {
                for (int x = 0; x < site.Type.Width; x++)
                {
                    GridCell cell = site.Origin.Offset(x, y);
                    town.Has(cell).ShouldBeTrue(site.Name);
                    taken.Add(cell).ShouldBeTrue($"{site.Name} overlaps at {cell}");
                    town.GroundAt(cell).ShouldNotBe(Ground.Asphalt, site.Name);
                }
            }
        }
    }

    [Test]
    public void EveryDoorCanBeReachedFromTheSanctum()
    {
        TownMap town = planner.Plan(1);
        PathFinder paths = new();
        GridCell sanctum = town.First(SiteKind.Headquarters).Entrance;

        foreach (Site site in town.Sites.Where(site => site.Kind != SiteKind.Headquarters))
        {
            town.Walkable(site.Entrance).ShouldBeTrue(site.Name);
            IReadOnlyList<GridCell> path = paths.Find(town, sanctum, site.Entrance);
            // A single step to a far place is the fallback for no route at all.
            path.Count.ShouldBeGreaterThan(1, site.Name);
            path[^1].ShouldBe(site.Entrance);
        }
    }

    [Test]
    public void EveryKindOfSiteIsBuilt()
    {
        TownMap town = planner.Plan(1);

        foreach (SiteKind kind in Enum.GetValues<SiteKind>())
        {
            town.AllOf(kind).ShouldNotBeEmpty(kind.ToString());
        }
    }

    [Test]
    public void SameSeedPlansTheSameTown()
        => planner.Plan(5).Props.ShouldBe(planner.Plan(5).Props);

    [Test]
    public void EverybodyHasAHomeAndTheProphetIsFirst()
    {
        TownMap town = planner.Plan(3);

        List<Person> people = new PopulationBuilder().Populate(town, 3);

        people[0].IsProphet.ShouldBeTrue();
        people.Select(person => person.Id).ShouldBe(Enumerable.Range(0, people.Count));
        people.Select(person => person.Name).ShouldBeUnique();
        people.ShouldAllBe(person => person.Home >= 0);
        people.Count(person => person.Role == Role.Officer).ShouldBe(12);
    }
}
