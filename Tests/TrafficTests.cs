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
