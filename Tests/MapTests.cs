namespace Markwardt.CultManager;

internal sealed class MapTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void TheWholeTownFitsOnTheMapAndEveryPlaceOnItLeadsBack()
    {
        GameRig rig = new();
        IMapProjection projection = rig.Get<IMapProjection>();
        TownMap town = rig.Session.Town;
        Rect2 sheet = new Rect2(Vector2.Zero, projection.SizeOf(town)).Grow(0.5f);

        foreach (Vector2 grid in new[] { Vector2.Zero, new(town.Width - 1, 0), new(0, town.Height - 1), new(town.Width - 1, town.Height - 1), new(81.5f, 73.5f) })
        {
            Vector2 pixel = projection.ToMap(town, grid);

            sheet.HasPoint(pixel).ShouldBeTrue(grid.ToString());
            projection.ToGrid(town, pixel).DistanceTo(grid).ShouldBeLessThan(0.01f);
        }
    }

    [Test]
    public void TheMapComesIntoViewOnceThereArePeopleToKeepTrackOf()
    {
        GameRig rig = new();
        IUnlocks unlocks = rig.Get<IUnlocks>();

        rig.Cult.Stage = 5;
        unlocks.Has(Feature.Map).ShouldBeFalse();
        rig.Cult.Stage = 6;
        unlocks.Has(Feature.Map).ShouldBeTrue();
    }
}
