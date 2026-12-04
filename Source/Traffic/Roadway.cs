namespace Markwardt.CultManager;

/// <summary>
/// The cars on the streets.
/// </summary>
internal interface IRoadway
{
    /// <summary>
    /// Gets the cars.
    /// </summary>
    IReadOnlyList<Car> Cars { get; }

    /// <summary>
    /// Drives on.
    /// </summary>
    /// <param name="seconds">Seconds of driving.</param>
    void Update(double seconds);

    /// <summary>
    /// Gets where a car is, in fractional cells.
    /// </summary>
    /// <param name="car">The car.</param>
    /// <returns>Its position.</returns>
    Vector2 PositionOf(Car car);

    /// <summary>
    /// Gets the way a car points.
    /// </summary>
    /// <param name="car">The car.</param>
    /// <returns>Its heading.</returns>
    Facing FacingOf(Car car);
}

/// <inheritdoc />
internal sealed class Roadway(IGameSession session, ITownPlanner planner) : IRoadway
{
    private readonly List<Car> cars = [];
    private readonly Random random = new(5);
    private readonly int busy = 20;
    private readonly int quiet = 7;
    private TownMap? town;

    /// <inheritdoc />
    public IReadOnlyList<Car> Cars => cars;

    /// <inheritdoc />
    public void Update(double seconds)
    {
        if (town != session.Town)
        {
            town = session.Town;
            cars.Clear();
        }

        int wanted = session.State.IsNight ? quiet : busy;
        while (cars.Count < wanted)
        {
            cars.Add(Spawn(cars.Count));
        }

        for (int i = cars.Count - 1; i >= 0; i--)
        {
            Drive(cars[i], (float)seconds);
            // The roads empty one car at a time, as each leaves town.
            if (Left(cars[i]))
            {
                if (cars.Count > wanted)
                {
                    cars.RemoveAt(i);
                }
                else
                {
                    cars[i] = Spawn(i);
                    cars[i].Along = cars[i].Direction > 0 ? -2 : Length(cars[i]) + 2;
                }
            }
        }
    }

    /// <inheritdoc />
    public Vector2 PositionOf(Car car)
    {
        Street street = planner.Streets[car.Street];
        float lane = street.LaneMiddle(car.Direction, car.Lane);
        return street.AlongX ? new Vector2(car.Along, lane) : new Vector2(lane, car.Along);
    }

    /// <inheritdoc />
    public Facing FacingOf(Car car)
        => planner.Streets[car.Street].AlongX
            ? car.Direction > 0 ? Facing.SouthEast : Facing.NorthWest
            : car.Direction > 0 ? Facing.SouthWest : Facing.NorthEast;

    private Car Spawn(int index)
    {
        // Every lane is as likely as any other, so a wider road carries more of the traffic.
        int lane = random.Next(planner.Streets.Sum(each => each.LanesEachWay));
        int street = 0;
        while (lane >= planner.Streets[street].LanesEachWay)
        {
            lane -= planner.Streets[street].LanesEachWay;
            street++;
        }

        Car car = new()
        {
            Kind = index < 2 ? 7 : random.Next(7),
            Street = street,
            Lane = lane,
            Direction = random.Next(2) == 0 ? 1 : -1,
            Speed = 4.5f + (float)(random.NextDouble() * 1.5),
        };
        car.Along = random.Next((int)Length(car));
        return car;
    }

    private float Length(Car car)
        => planner.Streets[car.Street].AlongX ? session.Town.Width : session.Town.Height;

    private bool Left(Car car)
        => car.Along < -3 || car.Along > Length(car) + 3;

    private void Drive(Car car, float seconds)
    {
        float speed = car.Speed;
        foreach (Car other in cars)
        {
            if (other != car && other.Street == car.Street && other.Direction == car.Direction && other.Lane == car.Lane)
            {
                float gap = (other.Along - car.Along) * car.Direction;
                if (gap is > 0 and < 4.5f)
                {
                    speed = Math.Min(speed, gap < 3.2f ? 0f : other.Speed * 0.8f);
                }
            }
        }

        float before = car.Along;
        car.Along += speed * seconds * car.Direction;
        Street street = planner.Streets[car.Street];
        for (int i = 0; i < planner.Streets.Count; i++)
        {
            Street cross = planner.Streets[i];
            if (cross.AlongX == street.AlongX || car.Junction == i)
            {
                continue;
            }

            // A right turn goes this way along the crossing street.
            int right = street.AlongX ? car.Direction : -car.Direction;
            // With lanes to choose from, the curb lane turns right and the one by the center line turns left.
            int direction = street.LanesEachWay > 1
                ? car.Lane == street.LanesEachWay - 1 ? right : -right
                : random.Next(2) == 0 ? 1 : -1;
            // A turn ends in the lane on the same side as it began.
            int lane = direction == right ? cross.LanesEachWay - 1 : 0;
            float turn = cross.LaneMiddle(direction, lane);
            if ((before - turn) * (car.Along - turn) <= 0f && before != car.Along)
            {
                car.Junction = i;
                if (random.NextDouble() < 0.25)
                {
                    float position = street.LaneMiddle(car.Direction, car.Lane);
                    car.Junction = car.Street;
                    car.Street = i;
                    car.Direction = direction;
                    car.Lane = lane;
                    car.Along = position;
                    return;
                }
            }
        }
    }
}
