namespace Markwardt.CultManager;

internal sealed class SoakTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void ADayOfTownLifeKeepsEveryoneOnOpenGroundAndOnTheMap()
        => Soak(city: false);

    [Test]
    public void ADayOfCityLifeKeepsEveryoneOnOpenGroundAndOnTheMap()
        => Soak(city: true);

    [Test]
    public void AMarketSaturdayKeepsEveryoneOutOfTheStalls()
        => Soak(city: false, saturday: true);

    private void Soak(bool city, bool saturday = false)
    {
        GameRig rig = new();
        if (saturday)
        {
            rig.State.Minutes = (5 * 1440) + (7 * 60);
        }

        if (city)
        {
            rig.Cult.ReputationLevel = 13;
            rig.Get<ITravel>().View(Destination.City);
        }

        IFlock flock = rig.Get<IFlock>();
        ICrowds crowds = rig.Get<ICrowds>();
        TownMap town = rig.Session.Town;
        foreach (Person person in rig.State.People.Where(person => person.Role == Role.Drifter).Take(6).ToList())
        {
            flock.Join(person);
        }

        HashSet<GridCell> seats = [.. town.Props.Where(prop => prop.Kind == PropKind.Bench).Select(prop => prop.Cell)];
        List<string> trouble = [];
        for (int step = 0; step < 24 * 3; step++)
        {
            rig.Run(20);
            foreach (Person person in rig.State.People.Where(person => crowds.Visible(person)))
            {
                GridCell cell = GridCell.At(person.Position);
                if (!float.IsFinite(person.Position.X) || !float.IsFinite(person.Position.Y) || !town.Has(cell))
                {
                    trouble.Add($"{person.Name} is off the map at {person.Position}");
                }
                else if (!town.Walkable(cell) && !seats.Contains(cell))
                {
                    trouble.Add($"{person.Name} stands on blocked ground at {cell} ({person.Activity})");
                }
            }
        }

        trouble.Distinct().Take(20).ShouldBeEmpty();
    }
}
