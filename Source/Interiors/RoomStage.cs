namespace Markwardt.CultManager;

/// <summary>
/// Places the people of one room and walks them in, about and out. It only shows what the town has already
/// decided: nothing here changes the game.
/// </summary>
internal interface IRoomStage
{
    /// <summary>
    /// Gets everybody to be drawn.
    /// </summary>
    IReadOnlyCollection<RoomActor> Actors { get; }

    /// <summary>
    /// Begins showing a room. Whoever is in it at the next update is already settled.
    /// </summary>
    /// <param name="room">The room.</param>
    /// <param name="walkingIn">Somebody who is only now coming through the door, or -1.</param>
    void Open(RoomPlan room, int walkingIn = -1);

    /// <summary>
    /// Matches the room to those in it and walks them on.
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
    private readonly Dictionary<int, RoomActor> actors = [];
    private RoomPlan? room;
    private bool fresh;
    private int walker = -1;

    /// <inheritdoc />
    public IReadOnlyCollection<RoomActor> Actors => actors.Values;

    /// <inheritdoc />
    public void Open(RoomPlan room, int walkingIn = -1)
    {
        this.room = room;
        walker = walkingIn;
        fresh = true;
        actors.Clear();
    }

    /// <inheritdoc />
    public void Update(IReadOnlyList<Person> occupants, double seconds)
    {
        if (room is null)
        {
            return;
        }

        HashSet<int> present = [.. occupants.Select(person => person.Id)];
        foreach (RoomActor actor in actors.Values.Where(actor => !actor.Leaving && !present.Contains(actor.Person)).ToList())
        {
            actor.Spot = null;
            if (!Walk(room, actor, room.Doorstep))
            {
                actors.Remove(actor.Person);
            }
        }

        foreach (Person person in occupants)
        {
            Settle(room, person);
        }

        // Whoever has come to somebody goes and stands before them.
        foreach (Person person in occupants)
        {
            Meet(room, person);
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
            if (actors.TryGetValue(actor.Partner!.Value, out RoomActor? other) && !other.Walking && !(actor.Spot?.Use == SpotUse.Seat && other.Spot?.Use == SpotUse.Seat))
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

        if (actor.Seated && actor.Partner is null && person.Activity is Activity.AtHome or Activity.Relaxing or Activity.Drinking or Activity.Waiting)
        {
            actor.Companion = Beside(actor);
        }

        actor.Pose = Idle(person, spot, actor.Companion);
    }

    private bool Sits(Spot spot)
        => spot.Sits || spot.Use == SpotUse.Seat;

    private int? Beside(RoomActor actor)
        => actors.Values
            .FirstOrDefault(other => other != actor && !other.Walking && other.Spot is Spot theirs && Sits(theirs) && other.Position.DistanceTo(actor.Position) <= company)?.Person;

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

    // The one whose business it is crosses the room; the other stays put, but gets out of bed for it.
    private void Meet(RoomPlan room, Person person)
    {
        RoomActor actor = actors[person.Id];
        if (person.Doing is null && person.Partner is not null && actor.Spot?.Use == SpotUse.Bed)
        {
            actor.Spot = null;
            actor.Spot = Choose(room, person);
            Go(room, actor);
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
            if (person.Doing == DutyKind.Befriend && Table(room, actor, actors[met]))
            {
                return;
            }

            actor.Spot = Before(room, theirs, person.Id);
        }
        else
        {
            actor.Spot = Choose(room, person);
        }

        Go(room, actor);
    }

    // The two take seats together where there are any free, a table before a counter or a sofa. Whoever was
    // sought keeps their seat if there is one free beside it.
    private bool Table(RoomPlan room, RoomActor visitor, RoomActor host)
    {
        HashSet<Vector2> taken = [.. actors.Values.Where(actor => actor != visitor && actor != host && actor.Spot is not null).Select(actor => actor.Spot!.Position)];
        List<Spot> seats = [.. room.Spots.Where(spot => spot.Use == SpotUse.Seat && !taken.Contains(spot.Position))];
        (Spot Theirs, Spot Mine)[] pairs =
        [
            .. seats
                .SelectMany(theirs => seats.Where(mine => mine != theirs && mine.Position.DistanceTo(theirs.Position) <= table).Select(mine => (theirs, mine)))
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
            Go(room, host);
        }

        visitor.Spot = pairs[0].Mine;
        Go(room, visitor);
        return true;
    }

    private Spot Before(RoomPlan room, Spot theirs, int person)
    {
        HashSet<Vector2> taken = [.. actors.Values.Where(actor => actor.Person != person && actor.Spot is not null).Select(actor => actor.Spot!.Position)];
        Vector2 position = new[] { Facing.SouthWest, Facing.SouthEast, Facing.NorthWest, Facing.NorthEast }
            .Select(way => theirs.Position + way.Step)
            .FirstOrDefault(spot => spot.X > 0 && spot.Y > 0 && room.Free(new Vector2I((int)spot.X, (int)spot.Y)) && taken.All(other => other.DistanceTo(spot) >= 0.6f),
                theirs.Position + new Vector2(0, 0.8f));
        return new Spot { Use = SpotUse.Stand, Position = position, Facing = Toward(position, theirs.Position) };
    }

    private Facing Toward(Vector2 from, Vector2 to)
        => (to - from).ToFacing();

    private void Go(RoomPlan room, RoomActor actor)
    {
        if (!Walk(room, actor, actor.Spot!.Position))
        {
            actor.Path.Clear();
            actor.Position = actor.Spot.Position;
            actor.Facing = actor.Spot.Facing;
        }
    }

    private void Settle(RoomPlan room, Person person)
    {
        if (!actors.TryGetValue(person.Id, out RoomActor? actor))
        {
            bool settled = fresh && person.Id != walker;
            actor = new() { Person = person.Id, Position = room.Doorstep, Facing = Facing.NorthEast, Activity = person.Activity };
            actors[person.Id] = actor;
            actor.Spot = Choose(room, person);
            if (settled || !Walk(room, actor, actor.Spot.Position))
            {
                actor.Position = actor.Spot.Position;
                actor.Facing = actor.Spot.Facing;
            }
        }
        else if (actor.Leaving || actor.Activity != person.Activity)
        {
            actor.Activity = person.Activity;
            actor.Partner = null;
            actor.Spot = null;
            actor.Spot = Choose(room, person);
            Go(room, actor);
        }
    }

    private bool Walk(RoomPlan room, RoomActor actor, Vector2 to)
    {
        if (routes.Find(room, actor.Position, to) is not IReadOnlyList<Vector2> way)
        {
            return false;
        }

        actor.Path.Clear();
        foreach (Vector2 point in way)
        {
            actor.Path.Enqueue(point);
        }

        return true;
    }

    private void Advance(RoomActor actor, float distance)
    {
        while (distance > 0 && actor.Path.TryPeek(out Vector2 next))
        {
            Vector2 left = next - actor.Position;
            float length = left.Length();
            if (length > 0.001f)
            {
                actor.Facing = Math.Abs(left.X) > Math.Abs(left.Y)
                    ? left.X > 0 ? Facing.SouthEast : Facing.NorthWest
                    : left.Y > 0 ? Facing.SouthWest : Facing.NorthEast;
            }

            float step = Math.Min(distance, length);
            actor.Position = step >= length ? next : actor.Position + (left / length * step);
            actor.Walked = (actor.Walked + step) % 64f;
            distance -= step;
            if (step >= length)
            {
                actor.Path.Dequeue();
                if (!actor.Walking && actor.Spot is Spot spot)
                {
                    actor.Facing = spot.Facing;
                }
            }
        }
    }

    private Spot Choose(RoomPlan room, Person person)
    {
        HashSet<Vector2> taken = [.. actors.Values.Where(actor => actor.Person != person.Id && actor.Spot is not null).Select(actor => actor.Spot!.Position)];
        // Nobody lies down while they are being spoken to.
        Activity activity = person.Partner is not null && person.Activity is Activity.Sleeping or Activity.Recovering ? Activity.AtHome : person.Activity;
        foreach (SpotUse use in Wants(activity))
        {
            List<Spot> open = [.. room.Spots.Where(spot => spot.Use == use && !taken.Contains(spot.Position))];
            if (open.Count > 0)
            {
                // Workers and sleepers fill their places in order; others spread themselves about.
                return open[use is SpotUse.Work or SpotUse.Bed ? 0 : person.Id * 7 % open.Count];
            }
        }

        return new Spot { Use = SpotUse.Stand, Position = Spare(room, person.Id, taken), Facing = person.Id % 2 == 0 ? Facing.SouthWest : Facing.SouthEast };
    }

    // Anywhere on the floor that can be walked to, which the inside of the lockup cannot.
    private Vector2 Spare(RoomPlan room, int person, HashSet<Vector2> taken)
    {
        List<Vector2> floor = [.. Enumerable.Range(0, room.Width * (room.Depth - 1))
            .Select(index => new Vector2I(index % room.Width, index / room.Width))
            .Where(room.Free)
            .Select(cell => new Vector2(cell.X + 0.5f, cell.Y + 0.5f))
            .Where(position => !taken.Contains(position))];
        // Begun at a different place for each, so that they spread about.
        int first = person * 37;
        foreach (Vector2 position in Enumerable.Range(0, floor.Count).Select(step => floor[(first + step) % floor.Count]))
        {
            if (routes.Find(room, room.Doorstep, position) is not null)
            {
                return position;
            }
        }

        return new Vector2(room.Door + 0.5f, room.Depth - 0.5f);
    }

    private IReadOnlyList<SpotUse> Wants(Activity activity)
        => activity switch
        {
            Activity.Working => [SpotUse.Work, SpotUse.Stand],
            Activity.Sleeping or Activity.Recovering => [SpotUse.Bed, SpotUse.Seat],
            Activity.AtHome => [SpotUse.Seat, SpotUse.Stand],
            Activity.Shopping => [SpotUse.Browse, SpotUse.Stand],
            Activity.Jailed => [SpotUse.Cell],
            Activity.Gathering or Activity.Mission => [SpotUse.Circle, SpotUse.Stand],
            _ => [SpotUse.Seat, SpotUse.Stand],
        };
}
