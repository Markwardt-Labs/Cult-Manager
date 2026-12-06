namespace Markwardt.CultManager;

/// <summary>
/// Places the people of one building in its rooms and walks them in, about, up and down its stairs and out. It
/// only shows what the town has already decided: nothing here changes the game.
/// </summary>
internal interface IRoomStage
{
    /// <summary>
    /// Gets everybody to be drawn.
    /// </summary>
    IReadOnlyCollection<RoomActor> Actors { get; }

    /// <summary>
    /// Begins showing a building. Whoever is in it at the next update is already settled.
    /// </summary>
    /// <param name="building">The building.</param>
    /// <param name="walkingIn">Somebody who is only now coming through the door, or -1.</param>
    void Open(BuildingPlan building, int walkingIn = -1);

    /// <summary>
    /// Matches the building to those in it and walks them on.
    /// </summary>
    /// <param name="occupants">Who is in the building.</param>
    /// <param name="seconds">Seconds of walking.</param>
    void Update(IReadOnlyList<Person> occupants, double seconds);
}

/// <inheritdoc />
internal sealed class RoomStage(IRoomRoutes routes) : IRoomStage
{
    private readonly float pace = 1.8f;
    private readonly float company = 1.1f;
    private readonly float table = 1.5f;
    private readonly float bedding = 1.4f;
    private readonly Dictionary<int, RoomActor> actors = [];
    private BuildingPlan? building;
    private bool fresh;
    private int walker = -1;

    /// <inheritdoc />
    public IReadOnlyCollection<RoomActor> Actors => actors.Values;

    /// <inheritdoc />
    public void Open(BuildingPlan building, int walkingIn = -1)
    {
        this.building = building;
        walker = walkingIn;
        fresh = true;
        actors.Clear();
    }

    /// <inheritdoc />
    public void Update(IReadOnlyList<Person> occupants, double seconds)
    {
        if (building is null)
        {
            return;
        }

        HashSet<int> present = [.. occupants.Select(person => person.Id)];
        foreach (RoomActor actor in actors.Values.Where(actor => !actor.Leaving && !present.Contains(actor.Person)).ToList())
        {
            actor.Spot = null;
            if (!Walk(building, actor, 0, building.Doorstep))
            {
                actors.Remove(actor.Person);
            }
        }

        foreach (Person person in occupants)
        {
            Settle(building, person);
        }

        // Whoever has come to somebody goes and stands before them.
        foreach (Person person in occupants)
        {
            Meet(building, person);
        }

        fresh = false;
        foreach (RoomActor actor in actors.Values.ToList())
        {
            Advance(actor, (float)seconds * pace);
            if (actor.Leaving && !actor.Walking)
            {
                actors.Remove(actor.Person);
            }
        }

        foreach (RoomActor actor in actors.Values.Where(actor => actor.Partner is not null && !actor.Walking))
        {
            // Those sat at a table keep to it rather than twisting round on their seats.
            if (actors.TryGetValue(actor.Partner!.Value, out RoomActor? other) && !other.Walking && other.Floor == actor.Floor && !(actor.Spot?.Use == SpotUse.Seat && other.Spot?.Use == SpotUse.Seat))
            {
                actor.Facing = Toward(actor.Position, other.Position);
                other.Facing = Toward(other.Position, actor.Position);
            }
        }

        Dictionary<int, Person> inside = occupants.ToDictionary(person => person.Id);
        foreach (RoomActor actor in actors.Values)
        {
            Settled(actor, inside.GetValueOrDefault(actor.Person));
        }
    }

    // What somebody is seen at once they are where they were going. The town's word comes first; otherwise it
    // follows from what they are there for and what the spot is for.
    private void Settled(RoomActor actor, Person? person)
    {
        Spot? spot = actor.Walking ? null : actor.Spot;
        actor.Lying = spot?.Use == SpotUse.Bed;
        actor.Seated = spot is not null && Sits(spot);
        actor.Companion = null;
        actor.Pose = Pose.None;
        if (spot is null || person is null || actor.Lying)
        {
            return;
        }

        if (person.Pose != Pose.None)
        {
            actor.Pose = person.Pose;
            actor.Companion = person.Partner;
            return;
        }

        if (actor.Seated && actor.Partner is null && person.Activity is Activity.AtHome or Activity.Relaxing or Activity.Drinking or Activity.Waiting or Activity.Visiting)
        {
            actor.Companion = Beside(actor);
        }

        actor.Pose = Idle(person, spot, actor.Companion);
    }

    private bool Sits(Spot spot)
        => spot.Sits || spot.Use == SpotUse.Seat;

    private int? Beside(RoomActor actor)
        => actors.Values
            .FirstOrDefault(other => other != actor && !other.Walking && other.Spot is Spot theirs && Sits(theirs) && Near(other, actor, company))?.Person;

    // Close by, and with no wall between.
    private bool Near(RoomActor first, RoomActor second, float reach)
        => first.Floor == second.Floor
            && first.Position.DistanceTo(second.Position) <= reach
            && building!.Floors[first.Floor].RoomAt(first.Position) == building.Floors[second.Floor].RoomAt(second.Position);

    private Pose Idle(Person person, Spot spot, int? companion)
        => person.Activity switch
        {
            Activity.Working => spot.Use switch
            {
                SpotUse.Work => spot.Pose == Pose.None ? Pose.Work : spot.Pose,
                SpotUse.Browse => Pose.Browse,
                SpotUse.Seat => Pose.Type,
                _ => Pose.None,
            },
            Activity.Eating => Pose.Eat,
            Activity.Drinking => spot.Pose == Pose.Dance ? Pose.Dance : companion is not null ? Pose.Talk : Pose.Drink,
            Activity.Studying => Pose.Read,
            Activity.Praying => Pose.Pray,
            Activity.Chores => person.Id % 2 == 0 ? Pose.Sweep : Pose.Work,
            // The cult at its ordinary gathering kneels; a mission says for itself what its people do.
            Activity.Gathering => spot.Use == SpotUse.Circle && person.Mission == 0 ? Pose.Pray : Pose.None,
            Activity.Shopping => spot.Use == SpotUse.Browse ? spot.Pose == Pose.None ? Pose.Browse : spot.Pose : Pose.None,
            Activity.Sleeping or Activity.Recovering or Activity.Jailed or Activity.Mission => Pose.None,
            _ => companion is not null ? Pose.Talk : spot.Pose != Pose.None ? spot.Pose : Pastime(person, Sits(spot)),
        };

    private Pose Pastime(Person person, bool seated)
        => (person.Id % 4) switch
        {
            0 => Pose.Read,
            1 => seated ? Pose.Drink : Pose.Phone,
            _ => Pose.None,
        };

    // The one whose business it is goes over; the other stays put, but gets out of bed for it.
    private void Meet(BuildingPlan building, Person person)
    {
        RoomActor actor = actors[person.Id];
        if (person.Doing is null && person.Partner is not null && actor.Spot?.Use == SpotUse.Bed)
        {
            actor.Spot = null;
            actor.Spot = Choose(building, person);
            Go(building, actor);
        }

        int? partner = person.Doing is not null && person.Partner is int id && actors.ContainsKey(id) ? id : null;
        if (partner == actor.Partner)
        {
            return;
        }

        actor.Partner = partner;
        actor.Spot = null;
        if (partner is int met && actors[met].Spot is Spot theirs)
        {
            if (person.Doing == DutyKind.Befriend && Table(building, actor, actors[met]))
            {
                return;
            }

            actor.Spot = Before(building, theirs, person.Id);
        }
        else
        {
            actor.Spot = Choose(building, person);
        }

        Go(building, actor);
    }

    // The two take seats together where there are any free, a table before a counter or a sofa. Whoever was
    // sought keeps their seat if there is one free beside it.
    private bool Table(BuildingPlan building, RoomActor visitor, RoomActor host)
    {
        HashSet<(int, Vector2)> taken = Taken(visitor.Person, host.Person);
        FloorPlan floor = building.Floors[host.Spot!.Floor];
        List<Spot> seats = [.. floor.Spots.Where(spot => spot.Use == SpotUse.Seat && !taken.Contains((spot.Floor, spot.Position)))];
        (Spot Theirs, Spot Mine)[] pairs =
        [
            .. seats
                .SelectMany(theirs => seats.Where(mine => mine != theirs && mine.Position.DistanceTo(theirs.Position) <= table && floor.RoomAt(mine.Position) == floor.RoomAt(theirs.Position)).Select(mine => (theirs, mine)))
                .OrderByDescending(pair => pair.theirs.AtTable && pair.mine.AtTable)
                .ThenByDescending(pair => pair.theirs == host.Spot)
                .ThenBy(pair => pair.theirs.Position.DistanceSquaredTo(host.Position))
                .ThenBy(pair => pair.mine.Position.DistanceSquaredTo(pair.theirs.Position))
                .Take(1),
        ];
        if (pairs.Length == 0)
        {
            return false;
        }

        if (host.Spot != pairs[0].Theirs)
        {
            host.Spot = pairs[0].Theirs;
            Go(building, host);
        }

        visitor.Spot = pairs[0].Mine;
        Go(building, visitor);
        return true;
    }

    private HashSet<(int, Vector2)> Taken(params int[] but)
        => [.. actors.Values.Where(actor => !but.Contains(actor.Person) && actor.Spot is not null).Select(actor => (actor.Spot!.Floor, actor.Spot.Position))];

    private Spot Before(BuildingPlan building, Spot theirs, int person)
    {
        HashSet<(int Floor, Vector2 Position)> taken = Taken(person);
        FloorPlan floor = building.Floors[theirs.Floor];
        int room = floor.RoomAt(theirs.Position);
        Vector2? beside = new[] { Facing.SouthWest, Facing.SouthEast, Facing.NorthWest, Facing.NorthEast }
            .Select(way => theirs.Position + way.Step)
            .Where(spot => Bare(floor, spot, room) && taken.All(other => other.Floor != theirs.Floor || other.Position.DistanceTo(spot) >= 0.6f))
            .Select(spot => (Vector2?)spot)
            .FirstOrDefault();
        // Hemmed in, the nearest bare floor of the same room will do, never on top of the furniture.
        Vector2 position = beside ?? Enumerable.Range(0, building.Depth)
            .SelectMany(row => Enumerable.Range(0, building.Width).Select(column => new Vector2(column + 0.5f, row + 0.5f)))
            .Where(spot => Bare(floor, spot, room))
            .OrderBy(spot => spot.DistanceSquaredTo(theirs.Position))
            .FirstOrDefault(theirs.Position);
        return new Spot { Floor = theirs.Floor, Use = SpotUse.Stand, Position = position, Facing = Toward(position, theirs.Position) };
    }

    private bool Bare(FloorPlan floor, Vector2 spot, int room)
        => spot.X > 0 && spot.Y > 0 && floor.Free(new Vector2I((int)spot.X, (int)spot.Y)) && floor.RoomAt(spot) == room;

    private Facing Toward(Vector2 from, Vector2 to)
        => (to - from).ToFacing();

    private void Go(BuildingPlan building, RoomActor actor)
    {
        if (!Walk(building, actor, actor.Spot!.Floor, actor.Spot.Position))
        {
            Put(actor, actor.Spot);
        }
    }

    private void Put(RoomActor actor, Spot spot)
    {
        actor.Path.Clear();
        actor.Floor = spot.Floor;
        actor.Position = spot.Position;
        actor.Facing = spot.Facing;
    }

    private void Settle(BuildingPlan building, Person person)
    {
        if (!actors.TryGetValue(person.Id, out RoomActor? actor))
        {
            bool settled = fresh && person.Id != walker;
            actor = new() { Person = person.Id, Position = building.Doorstep, Facing = Facing.NorthEast, Activity = person.Activity };
            actors[person.Id] = actor;
            actor.Spot = Choose(building, person);
            if (settled || !Walk(building, actor, actor.Spot.Floor, actor.Spot.Position))
            {
                Put(actor, actor.Spot);
            }
        }
        else if (actor.Leaving || actor.Activity != person.Activity)
        {
            actor.Activity = person.Activity;
            actor.Partner = null;
            actor.Spot = null;
            actor.Spot = Choose(building, person);
            Go(building, actor);
        }
    }

    private bool Walk(BuildingPlan building, RoomActor actor, int floor, Vector2 to)
    {
        List<(int Floor, Vector2 At)> way = [];
        int level = actor.Floor;
        Vector2 from = actor.Position;
        while (level != floor)
        {
            int rise = Math.Sign(floor - level);
            if (routes.Find(building.Floors[level], from, rise > 0 ? building.FootOfStairs : building.HeadOfStairs) is not IReadOnlyList<Vector2> toStairs)
            {
                return false;
            }

            way.AddRange(toStairs.Select(point => (level, point)));
            level += rise;
            from = rise > 0 ? building.HeadOfStairs : building.FootOfStairs;
            way.Add((level, from));
        }

        if (routes.Find(building.Floors[level], from, to) is not IReadOnlyList<Vector2> rest)
        {
            return false;
        }

        way.AddRange(rest.Select(point => (level, point)));
        actor.Path.Clear();
        foreach ((int Floor, Vector2 At) step in way)
        {
            actor.Path.Enqueue(step);
        }

        return true;
    }

    private void Advance(RoomActor actor, float distance)
    {
        while (distance > 0 && actor.Path.TryPeek(out (int Floor, Vector2 At) next))
        {
            Vector2 left = next.At - actor.Position;
            // The stairs are taken at once.
            float length = next.Floor == actor.Floor ? left.Length() : 0;
            if (length > 0.001f)
            {
                actor.Facing = Math.Abs(left.X) > Math.Abs(left.Y)
                    ? left.X > 0 ? Facing.SouthEast : Facing.NorthWest
                    : left.Y > 0 ? Facing.SouthWest : Facing.NorthEast;
            }

            float step = Math.Min(distance, length);
            bool arrived = step >= length;
            actor.Floor = next.Floor;
            actor.Position = arrived ? next.At : actor.Position + (left / length * step);
            actor.Walked = (actor.Walked + step) % 64f;
            distance -= step;
            if (arrived)
            {
                actor.Path.Dequeue();
                if (!actor.Walking && actor.Spot is Spot spot)
                {
                    actor.Facing = spot.Facing;
                }
            }
        }
    }

    // Somebody's own room comes first for whatever they want; then any room open to all.
    private Spot Choose(BuildingPlan building, Person person)
    {
        HashSet<(int, Vector2)> taken = Taken(person.Id);
        // Nobody lies down while they are being spoken to.
        Activity activity = person.Partner is not null && person.Activity is Activity.Sleeping or Activity.Recovering ? Activity.AtHome : person.Activity;
        bool faithful = building.Seat && (person.IsFollower || person.IsProphet);
        bool abed = activity is Activity.Sleeping or Activity.Recovering;
        // Rites and meetings crowd into the cult's room, guests and all, wherever else anybody may live in the house.
        bool gathered = building.Seat && (activity == Activity.Gathering || (faithful && activity == Activity.Mission));
        RoomAddress? mine = gathered ? building.Heart
            : building.Lodgings.TryGetValue(person.Id, out RoomAddress home) ? home
            : faithful && !abed ? building.Heart
            : null;
        List<Spot> spots = [.. building.Floors.SelectMany(floor => floor.Spots).Where(spot => !taken.Contains((spot.Floor, spot.Position)))];
        if (mine is RoomAddress own)
        {
            // A flat of several rooms is all its tenant's, but the rest of the faithful crowd only into the room itself.
            IEnumerable<Spot> theirs = gathered || !building.Lodgings.ContainsKey(person.Id)
                ? spots.Where(spot => Address(building, spot) == own)
                : spots.Where(spot => Within(building, Address(building, spot), own, abed)).OrderBy(spot => Address(building, spot) == own ? 0 : 1);
            if (Pick(theirs, activity, person.Id) is Spot found)
            {
                return found;
            }

            if (gathered && Spare(building, person.Id, taken, own) is Spot beside)
            {
                return beside;
            }
        }

        // Whoever of the faithful has no bed of their own here takes a free one or lays out a bedroll.
        if (faithful && abed && mine is null)
        {
            return spots.FirstOrDefault(spot => spot.Use == SpotUse.Bed && Open(building, spot)) ?? Bedroll(building, person.Id, taken);
        }

        // Callers wait where they are meant to, not wherever in the building a seat happens to be free.
        if (activity == Activity.Visiting && mine is null && Pick(spots.Where(spot => Open(building, spot) && building.At(Address(building, spot)).Use == RoomUse.Waiting), activity, person.Id) is Spot waiting)
        {
            return waiting;
        }

        // Others' beds are left to them.
        return Pick(spots.Where(spot => Open(building, spot)), activity, person.Id)
            ?? Spare(building, person.Id, taken, null)
            ?? new Spot { Use = SpotUse.Stand, Position = building.DoorCell + new Vector2(0.5f, 0.5f) };
    }

    // Nobody sleeps outside their own room.
    private bool Within(BuildingPlan building, RoomAddress address, RoomAddress own, bool abed)
        => address == own || (!abed && address.Floor == own.Floor && building.At(own).Suite > 0 && building.At(address).Suite == building.At(own).Suite);

    private bool Open(BuildingPlan building, Spot spot)
        => !building.At(Address(building, spot)).Private && !(spot.Use == SpotUse.Bed && building.Lodgings.ContainsValue(Address(building, spot)));

    // In a dormitory before the cult's room, and in its halls only once both are full; apart from each other while
    // there is room for that.
    private Spot Bedroll(BuildingPlan building, int person, HashSet<(int, Vector2)> taken)
    {
        List<(int Floor, Vector2 Position)> places = [.. building.Floors
            .SelectMany((storey, level) => Enumerable.Range(0, storey.Width * storey.Depth)
                .Select(index => new Vector2I(index % storey.Width, index / storey.Width))
                .Where(cell => storey.Free(cell) && !(level == 0 && cell == building.DoorCell))
                .Select(cell => (Floor: level, Position: new Vector2(cell.X + 0.5f, cell.Y + 0.5f), Address: new RoomAddress(level, storey.RoomAt(cell)))))
            .Where(place => place.Address == building.Heart || !building.At(place.Address).Private)
            .OrderBy(place => building.At(place.Address).Use == RoomUse.Dorm ? 0 : place.Address == building.Heart ? 1 : 2)
            .Select(place => (place.Floor, place.Position))
            .Where(place => !taken.Contains(place))];
        List<Spot> others = [.. actors.Values.Where(actor => actor.Person != person && actor.Spot is not null).Select(actor => actor.Spot!)];
        (int Floor, Vector2 Position) chosen = places
            .Where(place => others.All(other => other.Floor != place.Floor || other.Position.DistanceTo(place.Position) >= bedding))
            .Concat(places)
            // Last, and only until one will do, since finding a way is the dear part.
            .Where(place => routes.Find(building.Floors[place.Floor], place.Floor == 0 ? building.Doorstep : building.HeadOfStairs, place.Position) is not null)
            .DefaultIfEmpty((0, building.DoorCell + new Vector2(0.5f, 0.5f)))
            .First();
        return new Spot { Floor = chosen.Floor, Use = SpotUse.Bed, Position = chosen.Position, Facing = Facing.SouthWest, Rolled = true };
    }

    private Spot? Pick(IEnumerable<Spot> spots, Activity activity, int person)
    {
        List<Spot> among = [.. spots];
        foreach (SpotUse use in Wants(activity, person))
        {
            List<Spot> open = [.. among.Where(spot => spot.Use == use)];
            if (open.Count > 0)
            {
                // Workers and sleepers fill their places in order; others spread themselves about.
                return open[use is SpotUse.Work or SpotUse.Bed ? 0 : person * 7 % open.Count];
            }
        }

        return null;
    }

    private RoomAddress Address(BuildingPlan building, Spot spot)
        => new(spot.Floor, building.Floors[spot.Floor].RoomAt(spot.Position));

    // Anywhere on the floor of the room, or of any room open to all, that can be walked to, which the inside of
    // the lockup cannot.
    private Spot? Spare(BuildingPlan building, int person, HashSet<(int, Vector2)> taken, RoomAddress? within)
    {
        List<(int Floor, Vector2 Position)> floor = [.. building.Floors
            .SelectMany((storey, level) => Enumerable.Range(0, storey.Width * storey.Depth)
                .Select(index => new Vector2I(index % storey.Width, index / storey.Width))
                .Where(cell => storey.Free(cell) && !(level == 0 && cell == building.DoorCell))
                .Where(cell => within is RoomAddress only ? only == new RoomAddress(level, storey.RoomAt(cell)) : !storey.Rooms[storey.RoomAt(cell)].Private)
                .Select(cell => (level, new Vector2(cell.X + 0.5f, cell.Y + 0.5f))))
            .Where(place => !taken.Contains(place))];
        // Begun at a different place for each, so that they spread about.
        int first = person * 37;
        foreach ((int level, Vector2 position) in Enumerable.Range(0, floor.Count).Select(step => floor[(first + step) % floor.Count]))
        {
            if (routes.Find(building.Floors[level], level == 0 ? building.Doorstep : building.HeadOfStairs, position) is not null)
            {
                return new Spot { Floor = level, Use = SpotUse.Stand, Position = position, Facing = person % 2 == 0 ? Facing.SouthWest : Facing.SouthEast };
            }
        }

        return null;
    }

    private IReadOnlyList<SpotUse> Wants(Activity activity, int person)
        => activity switch
        {
            // Where there is a dance floor most of those out for the night take to it, and the rest sit it out.
            Activity.Drinking => person % 4 == 0 ? [SpotUse.Seat, SpotUse.Stand, SpotUse.Dance] : [SpotUse.Dance, SpotUse.Seat, SpotUse.Stand],
            Activity.Working => [SpotUse.Work, SpotUse.Stand],
            Activity.Sleeping or Activity.Recovering => [SpotUse.Bed, SpotUse.Seat],
            Activity.AtHome => [SpotUse.Seat, SpotUse.Stand],
            Activity.Praying => [SpotUse.Circle, SpotUse.Seat, SpotUse.Stand],
            Activity.Chores => [SpotUse.Stand],
            Activity.Shopping => [SpotUse.Browse, SpotUse.Stand],
            Activity.Jailed => [SpotUse.Cell],
            Activity.Gathering or Activity.Mission => [SpotUse.Circle, SpotUse.Stand],
            // Only a gym has anywhere to train, and whoever idles there does.
            _ => [SpotUse.Exercise, SpotUse.Seat, SpotUse.Stand],
        };
}
