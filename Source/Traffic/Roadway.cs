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

    /// <summary>
    /// Gets the ground a car covers, in cells.
    /// </summary>
    /// <param name="car">The car.</param>
    /// <returns>Its footprint.</returns>
    Rect2 FootprintOf(Car car);

    /// <summary>
    /// Gets what the light now shows to a street at one of its crossings.
    /// </summary>
    /// <param name="street">The street that is looking, an index into the planner's streets.</param>
    /// <param name="crossing">The street it meets there.</param>
    /// <returns>The lamp that is lit.</returns>
    Lamp LampFor(int street, int crossing);
}

/// <inheritdoc />
internal sealed class Roadway(IGameSession session, ITrafficLights lights, ICrowds crowds) : IRoadway
{
    private readonly List<Car> cars = [];
    private readonly List<Vector2> walkers = [];
    private readonly Random random = new(5);
    private readonly int[] civilian = [0, 1, 2, 3, 4, 5, 9, 10, 11, 12, 13, 14, 15];
    private readonly int busy = 20;
    private readonly int quiet = 7;
    private readonly float halfLength = 1.15f;
    private readonly float halfWidth = 0.55f;
    private readonly float spacing = 3f;

    // Nothing is allowed to jam the town for ever: after this long a car squeezes by.
    private readonly float patience = 4f;
    // Cars come and go this far past the edge of town, further out than the camera can see.
    private readonly float beyond = 96f;
    private TownMap? town;
    private double driven;
    private bool settled;

    /// <inheritdoc />
    public IReadOnlyList<Car> Cars => cars;

    /// <inheritdoc />
    public void Update(double seconds)
    {
        if (town != session.Town)
        {
            town = session.Town;
            driven = 0;
            settled = false;
            cars.Clear();
        }

        driven += seconds;
        walkers.Clear();
        walkers.AddRange(session.State.People.Where(person => crowds.Visible(person) && OnRoad(person.Position)).Select(person => person.Position));

        // The counts are for the town itself; the road out of it carries its share besides.
        float reach = (session.Town.Width + session.Town.Height) / 2f;
        int wanted = (int)MathF.Round((session.State.IsNight ? quiet : busy) * (reach + (2 * beyond)) / reach);
        // A town is first seen with its traffic already about; any that joins later drives in from out of sight.
        while (cars.Count < wanted && Spawn(cars.Count, settled) is Car added)
        {
            cars.Add(added);
        }

        settled = true;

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
                else if (Spawn(i, true) is Car next)
                {
                    cars[i] = next;
                }
            }
        }
    }

    /// <inheritdoc />
    public Vector2 PositionOf(Car car)
    {
        Street street = session.Town.Streets[car.Street];
        float lane = street.LaneMiddle(car.Direction, car.Lane);
        return street.AlongX ? new Vector2(car.Along, lane) : new Vector2(lane, car.Along);
    }

    /// <inheritdoc />
    public Facing FacingOf(Car car)
        => session.Town.Streets[car.Street].AlongX
            ? car.Direction > 0 ? Facing.SouthEast : Facing.NorthWest
            : car.Direction > 0 ? Facing.SouthWest : Facing.NorthEast;

    /// <inheritdoc />
    public Rect2 FootprintOf(Car car)
    {
        Vector2 half = session.Town.Streets[car.Street].AlongX ? new Vector2(halfLength, halfWidth) : new Vector2(halfWidth, halfLength);
        return new Rect2(PositionOf(car) - half, half * 2);
    }

    /// <inheritdoc />
    public Lamp LampFor(int street, int crossing)
        => lights.At(street, crossing, driven);

    private bool OnRoad(Vector2 position)
    {
        GridCell cell = GridCell.At(position);
        return session.Town.Has(cell) && session.Town.GroundAt(cell) is Ground.Asphalt or Ground.YellowSouth or Ground.YellowEast
            or Ground.DashSouth or Ground.DashEast or Ground.CrossingX or Ground.CrossingY;
    }

    // A new car, anywhere on the roads or driving in from far out; null when there is no room to come in.
    private Car? Spawn(int index, bool entering)
    {
        Car car = Place(index, entering);
        for (int attempt = 0; attempt < 30 && !Clear(car, car); attempt++)
        {
            car = Place(index, entering);
        }

        return entering && !Clear(car, car) ? null : car;
    }

    private Car Place(int index, bool entering)
    {
        // Every lane is as likely as any other, so a wider road carries more of the traffic.
        int lane = random.Next(session.Town.Streets.Sum(each => each.LanesEachWay));
        int street = 0;
        while (lane >= session.Town.Streets[street].LanesEachWay)
        {
            lane -= session.Town.Streets[street].LanesEachWay;
            street++;
        }

        Car car = new()
        {
            // Two cruisers and a single school bus; the rest are anybody's.
            Kind = index < 2 ? 7 : index == 2 ? 6 : civilian[random.Next(civilian.Length)],
            Street = street,
            Lane = lane,
            Direction = random.Next(2) == 0 ? 1 : -1,
            Speed = 4.5f + (float)(random.NextDouble() * 1.5),
        };
        float away = beyond - random.Next(12);
        car.Along = entering ? car.Direction > 0 ? -away : Length(car) + away : random.Next((int)(Length(car) + (2 * beyond))) - beyond;
        return car;
    }

    // Whether there is room for a car where it is about to be put.
    private bool Clear(Car car, Car except)
    {
        Rect2 room = FootprintOf(car).Grow(0.4f);
        return cars.All(other => other == except
            || (!room.Intersects(FootprintOf(other))
                && (other.Street != car.Street || other.Direction != car.Direction || other.Lane != car.Lane || Math.Abs(other.Along - car.Along) >= spacing)));
    }

    private float Length(Car car)
        => session.Town.Streets[car.Street].AlongX ? session.Town.Width : session.Town.Height;

    private bool Left(Car car)
        => car.Direction > 0 ? car.Along > Length(car) + beyond : car.Along < -beyond;

    private bool SameLane(Car car, Car other)
        => other.Street == car.Street && other.Direction == car.Direction && other.Lane == car.Lane;

    // How far the car ahead in the same lane lets this one go.
    private float RoomBehind(Car car, float reach)
    {
        foreach (Car other in cars)
        {
            float gap = (other.Along - car.Along) * car.Direction;
            if (other != car && SameLane(car, other) && gap > 0)
            {
                reach = Math.Min(reach, Math.Max(0, gap - spacing));
            }
        }

        return reach;
    }

    // How far the lights let a car go.
    private float RoomBeforeLights(Car car, float reach, float seconds)
    {
        Street street = session.Town.Streets[car.Street];
        for (int i = 0; i < session.Town.Streets.Count; i++)
        {
            Street cross = session.Town.Streets[i];
            if (cross.AlongX == street.AlongX)
            {
                continue;
            }

            // The line is just short of the crosswalk.
            float line = car.Direction > 0 ? cross.Start - 0.5f - halfLength : cross.End - 0.5f + halfLength;
            float distance = (line - car.Along) * car.Direction;
            if (distance < -0.05f || distance > reach + 3f)
            {
                continue;
            }

            bool stop = LampFor(car.Street, i) switch
            {
                Lamp.Red => true,
                Lamp.Amber => distance > car.Speed * 0.8f,
                _ => Full(car, cross),
            };
            if (stop)
            {
                float easing = car.Speed * seconds * Math.Clamp(distance / 3f, 0.3f, 1f);
                reach = Math.Min(reach, Math.Min(Math.Max(0, distance), easing));
            }
        }

        return reach;
    }

    // Nobody drives into a junction they could not drive out of.
    private bool Full(Car car, Street cross)
    {
        float exit = car.Direction > 0 ? cross.End - 0.5f : cross.Start - 0.5f;
        return cars.Any(other => other != car && SameLane(car, other) && other.Pace < 0.5f
            && (other.Along - car.Along) * car.Direction > 0 && (other.Along - exit) * car.Direction < spacing + halfLength);
    }

    // Whether crossing traffic, or somebody on foot, is just ahead.
    private bool Obstructed(Car car, float reach)
    {
        Vector2 heading = session.Town.Streets[car.Street].AlongX ? new Vector2(car.Direction, 0) : new Vector2(0, car.Direction);
        Vector2 position = PositionOf(car);
        Rect2 ahead = FootprintOf(car);
        ahead.Position += heading * (reach + 0.4f);
        if (cars.Any(other => other != car && !SameLane(car, other) && (PositionOf(other) - position).Dot(heading) > 0.1f && ahead.Intersects(FootprintOf(other))))
        {
            return true;
        }

        return walkers.Any(walker =>
        {
            Vector2 apart = walker - position;
            float forward = apart.Dot(heading);
            return forward > 0.3f && forward < halfLength + reach + 1f && Math.Abs(apart.Dot(new Vector2(-heading.Y, heading.X))) < 0.9f;
        });
    }

    private void Drive(Car car, float seconds)
    {
        if (seconds <= 0)
        {
            return;
        }

        float reach = RoomBeforeLights(car, RoomBehind(car, car.Speed * seconds), seconds);
        if (reach > 0 && Obstructed(car, reach))
        {
            car.Held += seconds;
            if (car.Held < patience)
            {
                reach = 0;
            }
        }
        else if (reach > 0)
        {
            car.Held = 0;
        }

        car.Pace = reach / seconds;
        float before = car.Along;
        car.Along += reach * car.Direction;
        Turn(car, before);
    }

    private void Turn(Car car, float before)
    {
        Street street = session.Town.Streets[car.Street];
        for (int i = 0; i < session.Town.Streets.Count; i++)
        {
            Street cross = session.Town.Streets[i];
            if (cross.AlongX == street.AlongX || car.Junction == i || (street.LanesEachWay > 2 && car.Lane == 1))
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
                Car turned = new() { Street = i, Direction = direction, Lane = lane, Along = street.LaneMiddle(car.Direction, car.Lane) };
                // Straight on instead, if somebody is where the turn would end.
                if (random.NextDouble() < 0.25 && Clear(turned, car))
                {
                    car.Junction = car.Street;
                    car.Street = turned.Street;
                    car.Direction = turned.Direction;
                    car.Lane = turned.Lane;
                    car.Along = turned.Along;
                    return;
                }
            }
        }
    }
}
