namespace Markwardt.CultManager;

internal sealed class TrackingTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void WhoeverIsFollowedStaysPutOnScreenThoughFramesAreUneven()
    {
        Tracking tracking = new() { Fineness = 3 };
        double[] frames = [0.016, 0.021, 0.009, 0.033];
        Vector2 position = new(100.3f, 50.7f);
        // Caught up before they set off.
        Vector2 view = tracking.Follow(1, position, position, 0.016);
        HashSet<Vector2> apart = [];
        for (int frame = 0; frame < 400; frame++)
        {
            double seconds = frames[frame % frames.Length];
            position += new Vector2(16, 8) * (float)seconds;
            view = tracking.Follow(1, view, position, seconds);
            apart.Add(tracking.Snap(position) - tracking.Snap(view));
        }

        apart.ShouldBe([Vector2.Zero]);
    }

    [Test]
    public void TheViewGlidesToSomebodyTakenUpOrSuddenlyElsewhere()
    {
        Tracking tracking = new();
        Vector2 target = new(200, 0);
        Vector2 view = tracking.Follow(1, Vector2.Zero, target, 0.016);
        view.X.ShouldBeInRange(1, 100);
        for (int frame = 0; frame < 100; frame++)
        {
            view = tracking.Follow(1, view, target, 0.016);
        }

        view.ShouldBe(target);

        view = tracking.Follow(1, view, new Vector2(700, 0), 0.016);

        view.X.ShouldBeInRange(201, 400);
    }
}
