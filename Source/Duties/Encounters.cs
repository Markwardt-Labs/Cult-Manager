namespace Markwardt.CultManager;

/// <summary>
/// Brings people face to face: those who talk, and those who come up to somebody at work to give, buy, take,
/// listen or answer the door. None of it is saved.
/// </summary>
internal interface IEncounters
{
    /// <summary>
    /// Gets the strangers passing through who have stopped for somebody. They are no townsfolk.
    /// </summary>
    IReadOnlyList<Person> Passersby { get; }

    /// <summary>
    /// Gets the visits under way.
    /// </summary>
    IReadOnlyList<Visit> Visits { get; }

    /// <summary>
    /// Brings somebody face to face with another: beside them out of doors, or in the same building.
    /// </summary>
    /// <param name="worker">Who goes to them.</param>
    /// <param name="other">Who is spoken to, who stops on their way to hear it.</param>
    /// <returns>Whether the two are face to face now.</returns>
    bool Face(Person worker, Person other);

    /// <summary>
    /// Moves the visits on, and lets go of anybody no longer being talked to.
    /// </summary>
    /// <param name="minutes">Game minutes that passed.</param>
    void Update(double minutes);
}

/// <inheritdoc />
internal sealed class Encounters : IEncounters
{
    private readonly float earshot = 2.5f;
    private readonly float draw = 14f;
    private readonly double longestStop = 30;
    private readonly double between = 15;
    private readonly double patience = 90;
    private readonly int crowd = 5;
    private readonly int[] strangers = [0, 1, 2, 3, 4, 5, 6, 7, 9, 10, 13, 15];
    private readonly List<Person> passersby = [];
    private readonly List<Visit> visits = [];
    private readonly Dictionary<int, double> stopped = [];
    private readonly HashSet<int> addressed = [];
    private readonly Dictionary<int, double> rested = [];
    private readonly Dictionary<int, double> next = [];
    private readonly IGameSession session;
    private readonly ITownLife life;
    private readonly ICrowds crowds;
    private readonly IDutyCatalog catalog;
    private readonly IFormations formations;
    private readonly IRecruiting recruiting;
    private readonly IUnlocks unlocks;
    private readonly ISignals signals;
    private readonly IGameClock clock;
    private int stranger;

    /// <summary>
    /// Initializes a new instance of the <see cref="Encounters"/> class.
    /// </summary>
    /// <param name="session">The game.</param>
    /// <param name="life">Walking.</param>
    /// <param name="crowds">Who can be seen.</param>
    /// <param name="catalog">The duties.</param>
    /// <param name="formations">Room to stand.</param>
    /// <param name="recruiting">How people take to the cult.</param>
    /// <param name="unlocks">What the player has learned.</param>
    /// <param name="signals">Sights and sounds.</param>
    /// <param name="clock">Time.</param>
    public Encounters(IGameSession session, ITownLife life, ICrowds crowds, IDutyCatalog catalog, IFormations formations, IRecruiting recruiting, IUnlocks unlocks, ISignals signals, IGameClock clock)
    {
        this.session = session;
        this.life = life;
        this.crowds = crowds;
        this.catalog = catalog;
        this.formations = formations;
        this.recruiting = recruiting;
        this.unlocks = unlocks;
        this.signals = signals;
        this.clock = clock;
        session.Started += Forget;
    }

    /// <inheritdoc />
    public IReadOnlyList<Person> Passersby => passersby;

    /// <inheritdoc />
    public IReadOnlyList<Visit> Visits => visits;

    /// <inheritdoc />
    public bool Face(Person worker, Person other)
    {
        if (other.At >= 0 && !other.IsMoving && !other.Outside && !session.Town.Sites[other.At].Type.Outdoor)
        {
            if (worker.At != other.At || worker.IsMoving)
            {
                return false;
            }

            Pair(worker, other);
            return true;
        }

        if (worker.Position.DistanceTo(other.Position) > earshot)
        {
            return false;
        }

        // Somebody caught on their way stops to hear it, though not for ever and not again at once.
        if (other.Mission == 0 && !other.IsProphet && !other.IsFollower)
        {
            if (other.IsMoving && rested.GetValueOrDefault(other.Id) <= session.State.Minutes)
            {
                other.Halted = true;
                other.Engaged = true;
                stopped.TryAdd(other.Id, 0);
            }

            addressed.Add(other.Id);
        }

        Vector2 spot = Beside(worker, other);
        if (worker.Position.DistanceTo(spot) > 0.15f)
        {
            // Two who stand in one another step apart.
            if (!worker.IsMoving && worker.Position.DistanceTo(other.Position) < 0.7f)
            {
                worker.Position = spot;
            }
            else
            {
                if (worker.Path.Count == 0 || worker.Path.Last().DistanceTo(spot) > 0.15f)
                {
                    life.Send(worker, spot, Activity.Mission);
                }

                return false;
            }
        }

        if (worker.IsMoving)
        {
            return false;
        }

        worker.Facing = (other.Position - worker.Position).ToFacing();
        if (!other.IsMoving)
        {
            other.Facing = (worker.Position - other.Position).ToFacing();
        }

        Pair(worker, other);
        return true;
    }

    /// <inheritdoc />
    public void Update(double minutes)
    {
        if (minutes <= 0)
        {
            return;
        }

        Release(minutes);
        foreach (Visit visit in visits.ToList())
        {
            Advance(visit, minutes);
        }

        foreach (Person host in session.State.People.Where(Hosting).ToList())
        {
            Invite(host);
        }

        float seconds = (float)(minutes / clock.Rate);
        foreach (Person passerby in passersby.ToList())
        {
            life.Step(passerby, seconds);
            if (!passerby.IsMoving && visits.All(visit => visit.Visitor != passerby))
            {
                passersby.Remove(passerby);
            }
        }
    }

    private void Forget()
    {
        passersby.Clear();
        visits.Clear();
        stopped.Clear();
        addressed.Clear();
        rested.Clear();
        next.Clear();
    }

    private void Pair(Person one, Person two)
    {
        // Taking turns: one speaks while the other listens.
        (one.Partner, two.Partner) = (two.Id, one.Id);
        one.Pose = Pose.Talk;
        two.Pose = Pose.Talk;
        // Nobody stays sat on a bench with their back half turned on whoever has come to talk.
        (one.Seated, two.Seated) = (false, false);
    }

    private Vector2 Beside(Person worker, Person other)
        => new[] { Facing.SouthEast, Facing.SouthWest, Facing.NorthWest, Facing.NorthEast }
            .Select(way => other.Position + way.Step)
            .Where(spot => session.Town.Walkable(GridCell.At(spot)))
            .OrderBy(spot => spot.DistanceSquaredTo(worker.Position))
            .FirstOrDefault(other.Position + Facing.SouthEast.Step);

    // Those stopped go on their way once nobody is speaking to them, or they have stood long enough.
    private void Release(double minutes)
    {
        foreach (int id in stopped.Keys.ToList())
        {
            Person person = session.State.People[id];
            stopped[id] += minutes;
            if (person.Halted && addressed.Contains(id) && stopped[id] < longestStop)
            {
                continue;
            }

            person.Halted = false;
            person.Engaged = false;
            rested[id] = session.State.Minutes + between;
            stopped.Remove(id);
        }

        addressed.Clear();
    }

    private bool Hosting(Person person)
        => person.Doing is DutyKind kind && Draws(kind) is not null && person.Mission == 0 && !person.IsMoving && person.At >= 0 && person.Labor.Idle is null
            && person.Activity == Activity.Mission && person.At == person.Labor.PostSite && crowds.Visible(person);

    private VisitKind? Draws(DutyKind kind)
        => kind switch
        {
            DutyKind.Beg => VisitKind.Give,
            DutyKind.BakeSale => VisitKind.Buy,
            DutyKind.Pamphlets => VisitKind.Take,
            DutyKind.Sermon => VisitKind.Listen,
            DutyKind.DoorKnocking => VisitKind.Answer,
            DutyKind.Pickpocket => VisitKind.Brush,
            _ => null,
        };

    private void Invite(Person host)
    {
        VisitKind kind = Draws(host.Doing!.Value)!.Value;
        int under = visits.Count(visit => visit.Host == host);
        // Money is only brought when there is some to bring.
        bool owed = host.Labor.Pledged > 0;
        if (under >= (kind == VisitKind.Listen ? crowd : 1)
            || next.GetValueOrDefault(host.Id) > session.State.Minutes
            || (!owed && kind is VisitKind.Give or VisitKind.Buy or VisitKind.Brush))
        {
            return;
        }

        next[host.Id] = session.State.Minutes + (kind is VisitKind.Take or VisitKind.Listen ? 4 : 2);
        if (kind == VisitKind.Answer)
        {
            Knock(host);
            return;
        }

        Place spot = Spot(host, kind);
        Person? visitor = Nearby(host);
        if (visitor is null)
        {
            // With the streets empty, whoever is owed something is passing through.
            if (owed && Stranger(spot.Position) is Person passing)
            {
                visitor = passing;
            }
            else
            {
                return;
            }
        }
        else
        {
            visitor.Engaged = true;
            life.Send(visitor, spot.Position, visitor.Activity);
        }

        visits.Add(new Visit { Host = host, Visitor = visitor, Kind = kind, Spot = spot, Duty = host.Doing.Value });
    }

    private Place Spot(Person host, VisitKind kind)
    {
        List<Vector2> taken = [host.Position, .. visits.Where(visit => visit.Host == host).Select(visit => visit.Spot.Position)];
        if (kind == VisitKind.Listen)
        {
            List<Place> audience = formations.Rows(host.Position, host.Facing, crowd, [host.Position]);
            return audience.FirstOrDefault(place => taken.All(other => other.DistanceTo(place.Position) >= 0.6f), audience[0]);
        }

        // Before them where there is room, or else beside them. A pocket is picked from the side.
        Facing[] ways = kind == VisitKind.Brush
            ? [Facing.SouthEast, Facing.NorthWest, Facing.SouthWest, Facing.NorthEast]
            : [host.Facing, Facing.SouthWest, Facing.SouthEast, Facing.NorthWest, Facing.NorthEast];
        Vector2 spot = ways.Select(way => host.Position + way.Step)
            .FirstOrDefault(candidate => session.Town.Walkable(GridCell.At(candidate)) && taken.All(other => other.DistanceTo(candidate) >= 0.6f), host.Position + host.Facing.Step);
        return new Place(spot, (host.Position - spot).ToFacing());
    }

    private Person? Nearby(Person host)
    {
        HashSet<int> sought = [.. session.State.People.Select(person => person.Subject)];
        return session.State.People
            .Where(person => !person.IsFollower && !person.IsProphet && !person.Gone && !person.Engaged && !sought.Contains(person.Id) && Available(person)
                && !person.Attending && rested.GetValueOrDefault(person.Id) <= session.State.Minutes && crowds.Visible(person) && person.Position.DistanceTo(host.Position) <= draw)
            .MinBy(person => person.Position.DistanceSquaredTo(host.Position));
    }

    private bool Available(Person person)
        => !person.Gone && person.Mission == 0 && person.JailedUntil <= session.State.Minutes && person.HurtUntil <= session.State.Minutes;

    // A point a little way off along the street, for a stranger to come from or go to.
    private Vector2? Offstage(Vector2 near)
        => new[] { 9, -9, 6, -6, 3, -3 }
            .SelectMany(distance => new[] { near + new Vector2(distance, 0), near + new Vector2(0, distance) })
            .Where(point => session.Town.Walkable(GridCell.At(point)))
            .Select(point => (Vector2?)point)
            .FirstOrDefault();

    // Somebody from out of town, coming along the street.
    private Person? Stranger(Vector2 to)
    {
        if (Offstage(to) is not Vector2 start)
        {
            return null;
        }

        stranger++;
        Person passing = new()
        {
            // Below zero, so as never to be taken for one of the town.
            Id = -1 - stranger,
            Name = "Passerby",
            Role = Role.Drifter,
            Look = strangers[stranger * 5 % strangers.Length],
            Position = start,
        };
        passersby.Add(passing);
        life.Send(passing, to, Activity.Relaxing);
        return passing;
    }

    // Whoever is home comes to the door.
    private void Knock(Person host)
    {
        Person? resident = crowds.Inside(host.At).FirstOrDefault(person => !person.IsFollower && !person.IsProphet && !person.Engaged && Available(person)
            && person.Activity != Activity.Sleeping && rested.GetValueOrDefault(person.Id) <= session.State.Minutes);
        if (resident is null)
        {
            return;
        }

        resident.Engaged = true;
        resident.Position = session.Town.Sites[host.At].Entrance.Center;
        visits.Add(new Visit { Host = host, Visitor = resident, Kind = VisitKind.Answer, Spot = new(resident.Position, (host.Position - resident.Position).ToFacing()), Duty = host.Doing!.Value, Arrived = true });
        signals.Show(resident, Reaction(resident));
    }

    private void Advance(Visit visit, double minutes)
    {
        (Person host, Person visitor) = (visit.Host, visit.Visitor);
        bool passing = visitor.Id < 0;
        if (!Hosting(host) || host.Doing != visit.Duty || !Available(visitor) || visitor.IsFollower)
        {
            Part(visit, false);
            return;
        }

        visit.Minutes += minutes;
        if (!visit.Arrived)
        {
            if (!visitor.IsMoving && visitor.Position.DistanceTo(visit.Spot.Position) < 0.3f)
            {
                visit.Arrived = true;
                visit.Minutes = 0;
                Greet(visit);
            }
            else if (visit.Minutes > patience || (!passing && visitor.Path.Count == 0))
            {
                Part(visit, false);
                return;
            }
            else
            {
                return;
            }
        }

        if (visit.Kind == VisitKind.Answer)
        {
            visitor.Outside = true;
        }

        visitor.Facing = visit.Spot.Facing;
        visitor.Partner = host.Id;
        visitor.Pose = visit.Kind switch
        {
            VisitKind.Give or VisitKind.Buy or VisitKind.Take => Pose.Offer,
            VisitKind.Answer => Pose.Talk,
            _ => Pose.None,
        };
        if (visit.Kind != VisitKind.Listen)
        {
            host.Facing = (visitor.Position - host.Position).ToFacing();
            host.Partner = visitor.Id;
            host.Pose = visit.Kind switch
            {
                VisitKind.Answer => Pose.Talk,
                _ => Pose.Offer,
            };
        }

        if (visit.Minutes >= Stay(visit.Kind))
        {
            Part(visit, true);
        }
    }

    private double Stay(VisitKind kind)
        => kind switch
        {
            VisitKind.Listen => 25,
            VisitKind.Answer => 8,
            VisitKind.Buy => 4,
            VisitKind.Brush => 1.5,
            _ => 3,
        };

    private void Greet(Visit visit)
    {
        switch (visit.Kind)
        {
            case VisitKind.Give or VisitKind.Buy:
                signals.Show(visit.Visitor, Bubble.Money);
                break;
            case VisitKind.Take:
                signals.Show(visit.Visitor, Bubble.Pamphlet);
                break;
            case VisitKind.Listen:
                signals.Show(visit.Visitor, Reaction(visit.Visitor));
                break;
            default:
                break;
        }
    }

    private Bubble Reaction(Person person)
        => person.Susceptibility < 0.7 ? Bubble.Anger : person.Confidence >= recruiting.Fondness ? Bubble.Heart : person.Susceptibility >= 1 ? Bubble.Exclaim : Bubble.Question;

    private void Part(Visit visit, bool done)
    {
        visits.Remove(visit);
        (Person host, Person visitor) = (visit.Host, visit.Visitor);
        if (done)
        {
            // A pocket's owner notices nothing, and a listener leaving drops something in the hat.
            if (catalog.Get(visit.Duty).ByHand && host.Labor.Pledged > 0)
            {
                if (visit.Kind == VisitKind.Listen)
                {
                    signals.Show(visitor, Bubble.Money);
                }

                Pay(host);
                if (visit.Kind is VisitKind.Give or VisitKind.Buy)
                {
                    signals.Show(host, Bubble.Heart);
                }
            }
        }

        if (visitor.Id < 0)
        {
            // On along the street and out of sight.
            life.Send(visitor, Offstage(visitor.Position) ?? visitor.Position, Activity.Relaxing);
            return;
        }

        rested[visitor.Id] = session.State.Minutes + (between * 4);
        visitor.Engaged = false;
        // Back to their day; somebody who only came to the door goes in again.
        if (visit.Kind != VisitKind.Answer && visitor.Mission == 0)
        {
            visitor.Goal = -1;
            visitor.Path.Clear();
        }
    }

    private void Pay(Person host)
    {
        int amount = host.Labor.Pledged;
        host.Labor.Pledged = 0;
        session.State.Cult.Money += amount;
        session.State.DutyTake.Money += amount;
        signals.Float(host, $"+${amount}", Tone.Good);
        if (host.IsProphet && unlocks.Has(Feature.Speed))
        {
            signals.Play(Cue.Coin);
        }
    }
}
