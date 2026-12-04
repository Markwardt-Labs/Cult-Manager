namespace Markwardt.CultManager;

internal sealed class FootprintOutlineTests(Node testScene) : TestClass(testScene)
{
    private readonly IsometricProjection projection = new();

    [Test]
    public void TheFarSidePassesBehindWhatStandsThereAndTheNearSideInFront()
    {
        GridCell origin = new(3, 5);
        IReadOnlyList<GroundLine> lines = new FootprintOutline(projection).Cut(origin, 4, 2);
        Vector2 anchor = projection.FootprintAnchor(origin, 4, 2);

        foreach (IGrouping<float, GroundLine> column in lines.GroupBy(line => line.From.X))
        {
            // The depth a building of this footprint sorts its strip of the same column at.
            float strip = MathF.Round(anchor.Y - (MathF.Abs(column.Key + 8 - anchor.X) / 2f));
            column.Min(line => line.Depth).ShouldBeLessThan(strip);
            column.Max(line => line.Depth).ShouldBeGreaterThan(strip);
        }

        lines.Count.ShouldBe(12);
        // Every end meets one other, so the pieces close into one ring.
        lines.SelectMany(line => new[] { line.From, line.To }).GroupBy(end => end).ShouldAllBe(meeting => meeting.Count() == 2);
    }
}
