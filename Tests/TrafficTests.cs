namespace Markwardt.CultManager;

internal sealed class TrafficTests(Node testScene) : TestClass(testScene)
{
    private readonly double step = 0.1;
    private readonly int steps = 12000;

    [Test]
    public void AvenuesArePaintedWithTwoLanesEachWayAndStreetsWithOne()
    {
        GameRig rig = new();
        TownMap town = rig.Session.Town;

        foreach (Street street in rig.Get<ITownPlanner>().Streets)
        {
            PaintedLanes(town, street).Count.ShouldBe(street.Asphalt == 8 ? 4 : 2);
        }
    }

    [Test]
    public void EveryCarDrivesDownTheMiddleOfAPaintedLaneOnTheRightAndEveryLaneIsUsed()
    {
        GameRig rig = new();
        IRoadway roadway = rig.Get<IRoadway>();
        IReadOnlyList<Street> streets = rig.Get<ITownPlanner>().Streets;
        List<List<float>> painted = [.. streets.Select(street => PaintedLanes(rig.Session.Town, street))];
        HashSet<(int Street, float Across)> driven = [];

        for (int tick = 0; tick < steps; tick++)
        {
            roadway.Update(step);
            foreach (Car car in roadway.Cars)
            {
                Street street = streets[car.Street];
                Vector2 position = roadway.PositionOf(car);
                float across = street.AlongX ? position.Y : position.X;
                painted[car.Street].ShouldContain(across);
                float center = street.Road - 0.5f + (street.Asphalt / 2f);
                (across > center).ShouldBe(street.AlongX == car.Direction > 0);
                driven.Add((car.Street, across));
            }
        }

        driven.Count.ShouldBe(painted.Sum(lanes => lanes.Count));
    }

    [Test]
    public void CarsTurnFromTheProperLaneWithoutJumping()
    {
        GameRig rig = new();
        IRoadway roadway = rig.Get<IRoadway>();
        IReadOnlyList<Street> streets = rig.Get<ITownPlanner>().Streets;
        Dictionary<Car, (int Street, int Direction, int Lane, Vector2 Position)> before = [];
        int rights = 0;
        int lefts = 0;

        for (int tick = 0; tick < steps; tick++)
        {
            roadway.Update(step);
            foreach (Car car in roadway.Cars)
            {
                Vector2 position = roadway.PositionOf(car);
                if (before.TryGetValue(car, out (int Street, int Direction, int Lane, Vector2 Position) last))
                {
                    position.DistanceTo(last.Position).ShouldBeLessThanOrEqualTo((float)(car.Speed * step) + 0.01f);
                    if (car.Street != last.Street)
                    {
                        Vector2 old = Heading(streets[last.Street], last.Direction);
                        bool right = Heading(streets[car.Street], car.Direction) == new Vector2(-old.Y, old.X);
                        last.Lane.ShouldBe(right ? streets[last.Street].LanesEachWay - 1 : 0);
                        car.Lane.ShouldBe(right ? streets[car.Street].LanesEachWay - 1 : 0);
                        rights += right ? 1 : 0;
                        lefts += right ? 0 : 1;
                    }
                }

                before[car] = (car.Street, car.Direction, car.Lane, position);
            }
        }

        rights.ShouldBeGreaterThan(0);
        lefts.ShouldBeGreaterThan(0);
    }

    [Test]
    public void ACrossingNeverLetsBothRoadsGoAtOnce()
    {
        GameRig rig = new();
        ITrafficLights lights = rig.Get<ITrafficLights>();
        IReadOnlyList<Street> streets = rig.Get<ITownPlanner>().Streets;
        int[] easts = [.. Enumerable.Range(0, streets.Count).Where(street => streets[street].AlongX)];
        int[] souths = [.. Enumerable.Range(0, streets.Count).Where(street => !streets[street].AlongX)];

        foreach (int east in easts)
        {
            foreach (int south in souths)
            {
                List<(Lamp East, Lamp South)> cycle = [.. Enumerable.Range(0, 120).Select(tick => (lights.At(east, south, tick * 0.25), lights.At(south, east, tick * 0.25)))];

                cycle.ShouldAllBe(shown => shown.East == Lamp.Red || shown.South == Lamp.Red);
                cycle.ShouldContain(shown => shown.East == Lamp.Green);
                cycle.ShouldContain(shown => shown.South == Lamp.Green);
            }
        }
    }

    [Test]
    public void NoCarCrossesTheLineOnRedAndTrafficKeepsMoving()
    {
        GameRig rig = new();
        IRoadway roadway = rig.Get<IRoadway>();
        IReadOnlyList<Street> streets = rig.Get<ITownPlanner>().Streets;
        Dictionary<Car, (int Street, float Along)> before = [];
        Dictionary<Car, double> waiting = [];
        int crossed = 0;
        int waited = 0;

        for (int tick = 0; tick < steps; tick++)
        {
            roadway.Update(step);
            foreach (Car car in roadway.Cars)
            {
                if (before.TryGetValue(car, out (int Street, float Along) last) && last.Street == car.Street)
                {
                    for (int cross = 0; cross < streets.Count; cross++)
                    {
                        if (streets[cross].AlongX == streets[car.Street].AlongX)
                        {
                            continue;
                        }

                        float line = car.Direction > 0 ? streets[cross].Start - 1.65f : streets[cross].End + 0.65f;
                        if ((line - last.Along) * car.Direction >= 0 && (car.Along - line) * car.Direction > 0.05f)
                        {
                            roadway.LampFor(car.Street, cross).ShouldNotBe(Lamp.Red);
                            crossed++;
                        }
                    }
                }

                before[car] = (car.Street, car.Along);
                waiting[car] = car.Pace > 0 ? 0 : waiting.GetValueOrDefault(car) + step;
                waited += car.Pace > 0 ? 0 : 1;
                waiting[car].ShouldBeLessThan(60);
            }
        }

        crossed.ShouldBeGreaterThan(100);
        waited.ShouldBeGreaterThan(0);
    }

    [Test]
    public void CarsDoNotDriveThroughEachOtherAtNormalSpeedOrFastForward()
    {
        // Fast forward takes traffic on in strides three times as long.
        foreach (double stride in new[] { step, step * 3 })
        {
            GameRig rig = new();
            IRoadway roadway = rig.Get<IRoadway>();
            int overlaps = 0;

            for (int tick = 0; tick < steps; tick++)
            {
                roadway.Update(stride);
                for (int i = 0; i < roadway.Cars.Count; i++)
                {
                    for (int j = i + 1; j < roadway.Cars.Count; j++)
                    {
                        overlaps += roadway.FootprintOf(roadway.Cars[i]).Intersects(roadway.FootprintOf(roadway.Cars[j])) ? 1 : 0;
                    }
                }
            }

            GD.Print($"Cars overlapping in {overlaps} of {steps} looks, {stride:0.0} seconds apart");
            overlaps.ShouldBeLessThan(steps / 200);
        }
    }

    [Test]
    public void ACarWaitsForSomebodyInItsWay()
    {
        GameRig rig = new();
        IRoadway roadway = rig.Get<IRoadway>();
        roadway.Update(0);
        Car car = roadway.Cars[0];
        foreach (Car other in roadway.Cars.Skip(1))
        {
            other.Speed = 0;
        }

        // A stretch of road well clear of any crossing, on the first street.
        (car.Street, car.Direction, car.Lane, car.Along) = (0, 1, 0, 10);
        Vector2 spot = roadway.PositionOf(car) + new Vector2(2.2f, 0);
        rig.State.Prophet.Position = spot;

        for (int tick = 0; tick < 20; tick++)
        {
            roadway.Update(step);
        }

        car.Along.ShouldBe(10);
        rig.State.Prophet.Position = new Vector2(2, 2);
        roadway.Update(step);
        car.Along.ShouldBeGreaterThan(10);
    }

    private Vector2 Heading(Street street, int direction)
        => street.AlongX ? new Vector2(direction, 0) : new Vector2(0, direction);

    // The middles of the lanes as the ground shows them, read where no other road meets the street.
    private List<float> PaintedLanes(TownMap town, Street street)
    {
        List<float> edges = [street.Road - 0.5f];
        for (int across = street.Road; across < street.Road + street.Asphalt; across++)
        {
            Ground ground = town.GroundAt(street.AlongX ? new GridCell(10, across) : new GridCell(across, 10));
            if (ground is Ground.YellowSouth or Ground.YellowEast or Ground.DashSouth or Ground.DashEast || across == street.Road + street.Asphalt - 1)
            {
                edges.Add(across + 0.5f);
            }
        }

        return [.. edges.Zip(edges.Skip(1), (near, far) => (near + far) / 2f)];
    }
}
