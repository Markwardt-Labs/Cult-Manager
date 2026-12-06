namespace Markwardt.CultManager;

internal sealed class PuddleTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void PuddlesStandOnlyOnPavedGroundAndAreTheSameEveryTime()
    {
        TownMap town = new GameRig().Session.Town;
        IPuddles puddles = new Puddles();

        IReadOnlyList<GridCell> cells = puddles.Cells(town);

        cells.Count.ShouldBeGreaterThan(0);
        List<Ground> grounds = [Ground.Asphalt, Ground.Sidewalk, Ground.Plaza, Ground.Concrete, Ground.Parking];
        cells.ShouldAllBe(cell => grounds.Contains(town.GroundAt(cell)));
        puddles.Cells(town).ShouldBe(cells);
    }
}
