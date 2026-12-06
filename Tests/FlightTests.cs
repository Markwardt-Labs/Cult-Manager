namespace Markwardt.CultManager;

internal sealed class FlightTests(Node testScene) : TestClass(testScene)
{
    private readonly IFlights flights = new Flights();
    private readonly Vector2 area = new(640, 360);

    [Test]
    public void BirdsCrossOnlyNowAndThenAndAlwaysAtTheSameTimes()
    {
        List<double> times = [.. Enumerable.Range(0, 200).Select(turn => (turn * 45.0) + 22.5)];

        int crossing = times.Count(time => flights.At(time, area) is not null);

        crossing.ShouldBeInRange(20, 100);
        times.Select(time => flights.At(time, area)?.Birds[0]).ShouldBe(times.Select(time => flights.At(time, area)?.Birds[0]));
    }

    [Test]
    public void AFlockFliesAcrossTheSkyAndOutOfIt()
    {
        double time = Enumerable.Range(0, 200).Select(turn => turn * 45.0).First(start => flights.At(start + 22.5, area) is not null);

        Flight early = flights.At(time + 1, area)!.Value;
        Flight late = flights.At(time + 40, area)!.Value;

        late.Birds[0].X.ShouldBeGreaterThan(early.Birds[0].X);
        early.Birds[0].X.ShouldBeLessThan(area.X);
        late.Birds[0].X.ShouldBeGreaterThan(area.X / 2);
        early.Birds.Count.ShouldBe(5);
    }
}
