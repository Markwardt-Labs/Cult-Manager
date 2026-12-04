namespace Markwardt.CultManager;

internal sealed class IsometricProjectionTests(Node testScene) : TestClass(testScene)
{
    private readonly IsometricProjection projection = new();

    [Test]
    public void ProjectsOntoDiamonds()
    {
        projection.ToScreen(new Vector2(1, 0)).ShouldBe(new Vector2(16, 8));
        projection.ToScreen(new Vector2(0, 1)).ShouldBe(new Vector2(-16, 8));
    }

    [Test]
    public void ToGridUndoesToScreen()
        => projection.ToGrid(projection.ToScreen(new Vector2(12.5f, 3.25f))).IsEqualApprox(new Vector2(12.5f, 3.25f)).ShouldBeTrue();

    [Test]
    public void CellsAreCenteredOnWholeNumbers()
        => GridCell.At(new Vector2(2.4f, 2.6f)).ShouldBe(new GridCell(2, 3));
}
