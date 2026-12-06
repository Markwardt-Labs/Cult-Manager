namespace Markwardt.CultManager;

internal sealed class ShorelineTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void WaterNeverReachesTheMiddleOfDryGround()
    {
        GameRig rig = new();
        IShoreline shore = rig.Get<IShoreline>();
        TownMap town = rig.Session.Town;

        IEnumerable<GridCell> flooded = from y in Enumerable.Range(0, town.Height)
                                        from x in Enumerable.Range(0, town.Width)
                                        let cell = new GridCell(x, y)
                                        where town.GroundAt(cell) != Ground.Water && shore.Depth(town, new Vector2(x, y)) > -0.05f
                                        select cell;

        flooded.ShouldBeEmpty();
    }

    [Test]
    public void ThePondKeepsItsMiddleAndLosesItsCorners()
    {
        GameRig rig = new();
        IShoreline shore = rig.Get<IShoreline>();
        TownMap town = rig.Session.Town;
        Site park = town.First(SiteKind.Park);
        Vector2 origin = new(park.Origin.X, park.Origin.Y);

        shore.Depth(town, origin + new Vector2(6, 5.5f)).ShouldBeGreaterThan(1f);
        shore.Depth(town, origin + new Vector2(3.2f, 5.5f)).ShouldBeGreaterThan(0f);
        // Just inside the outer corners of the water cells that stick out furthest.
        foreach (Vector2 corner in new Vector2[] { new(2.7f, 2.7f), new(9.3f, 2.7f), new(2.7f, 8.3f), new(9.3f, 8.3f) })
        {
            town.GroundAt(GridCell.At(origin + corner)).ShouldBe(Ground.Water);
            shore.Depth(town, origin + corner).ShouldBeLessThan(0f);
        }
    }
}
