namespace Markwardt.CultManager;

internal sealed class RippleTests(Node testScene) : TestClass(testScene)
{
    private readonly IRipples ripples = new Ripples();
    private readonly Vector2 area = new(640, 360);

    [Test]
    public void ARingSpreadsAndFadesThenStartsAgainElsewhere()
    {
        List<Ripple> life = [.. Enumerable.Range(0, 60).Select(step => ripples.At(3, step * 0.01, area))];

        int restarts = 0;
        for (int step = 1; step < life.Count; step++)
        {
            if (life[step].Fade > life[step - 1].Fade)
            {
                restarts++;
                life[step].Position.ShouldNotBe(life[step - 1].Position);
            }
            else
            {
                life[step].Radius.ShouldBeGreaterThan(life[step - 1].Radius);
            }
        }

        restarts.ShouldBe(1);
    }

    [Test]
    public void RingsStayInTheAreaAndAreTheSameEveryTime()
    {
        for (int i = 0; i < 60; i++)
        {
            Ripple ring = ripples.At(i, 12.34, area);

            ring.Position.X.ShouldBeInRange(0, area.X);
            ring.Position.Y.ShouldBeInRange(0, area.Y);
            ring.Fade.ShouldBeInRange(0, 1);
            ripples.At(i, 12.34, area).ShouldBe(ring);
        }
    }
}
