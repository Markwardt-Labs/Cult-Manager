namespace Markwardt.CultManager;

/// <summary>
/// Turns townspeople with time to themselves aside to somebody at work: to give, buy, take, listen or answer the
/// door. None of it is saved.
/// </summary>
internal interface IEncounters
{
    /// <summary>
    /// Gets the visits under way.
    /// </summary>
    IReadOnlyList<Visit> Visits { get; }

    /// <summary>
    /// Moves the visits on.
    /// </summary>
    /// <param name="minutes">Game minutes that passed.</param>
    void Update(double minutes);
}

/// <inheritdoc />
internal sealed class Encounters : IEncounters
{
    private readonly float draw = 14f;
    private readonly double between = 15;
    private readonly double patience = 90;
    private readonly int crowd = 5;
    private readonly List<Visit> visits = [];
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
    public Encounters(IGameSession session, ITownLife life, ICrowds crowds, IDutyCatalog catalog, IFormations formations, IRecruiting recruiting, IUnlocks unlocks, ISignals signals)
    {
        this.session = session;
        this.life = life;
        this.crowds = crowds;
        this.catalog = catalog;
        this.formations = formations;
        this.recruiting = recruiting;
        this.unlocks = unlocks;
        this.signals = signals;
        session.Started += Forget;
    }

    /// <inheritdoc />
    public IReadOnlyList<Visit> Visits => visits;

    /// <inheritdoc />
    public void Update(double minutes)
    {
        if (minutes <= 0)
        {
            return;
        }

        foreach (Visit visit in visits.ToList())
        {
            Advance(visit, minutes);
        }

        foreach (Person host in session.State.People.Where(Hosting).ToList())
        {
            Invite(host);
        }
    }

    private void Forget()
    {
        visits.Clear();
        rested.Clear();
        next.Clear();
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

        if (Passerby(host) is not Person visitor)
        {
            return;
        }

        Place spot = Spot(host, kind);
        // Somebody indoors steps out of the door to come.
        if (!crowds.Visible(visitor))
        {
            visitor.Position = session.Town.Sites[visitor.At].Entrance.Center;
        }

        visitor.Engaged = true;
        life.Send(visitor, spot.Position, visitor.Activity);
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

    // Of those with time to themselves hereabouts, one already in view, or else the nearest.
    private Person? Passerby(Person host)
    {
        HashSet<int> sought = [.. session.State.People.Select(person => person.Subject)];
        return crowds.Passing(host.At)
            .Where(person => !person.Engaged && !sought.Contains(person.Id) && rested.GetValueOrDefault(person.Id) <= session.State.Minutes)
            .OrderByDescending(person => crowds.Visible(person) && person.Position.DistanceTo(host.Position) <= draw)
            .ThenBy(person => person.Position.DistanceSquaredTo(host.Position))
            .FirstOrDefault();
    }

    private bool Available(Person person)
        => !person.Gone && person.Mission == 0 && person.JailedUntil <= session.State.Minutes && person.HurtUntil <= session.State.Minutes;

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
        // Whoever somebody has since set out to win over has an appointment to keep.
        if (!Hosting(host) || host.Doing != visit.Duty || !Available(visitor) || visitor.IsFollower || session.State.People.Any(worker => worker.Subject == visitor.Id))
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
            else if (visit.Minutes > patience || visitor.Path.Count == 0)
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
