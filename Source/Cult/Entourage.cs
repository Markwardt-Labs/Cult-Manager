namespace Markwardt.CultManager;

/// <summary>
/// The followers the prophet has called to his side, who keep with him wherever he goes: behind him in the street,
/// and in whatever building he walks into.
/// </summary>
internal interface IEntourage
{
    /// <summary>
    /// Gets how many followers are with the prophet.
    /// </summary>
    int Count { get; }

    /// <summary>
    /// Gets how many followers could be called now.
    /// </summary>
    int Callable { get; }

    /// <summary>
    /// Tells why the prophet cannot call anybody, or null if he can.
    /// </summary>
    /// <returns>The reason, or null.</returns>
    string? Refusal();

    /// <summary>
    /// Calls every follower who is free to the prophet's side.
    /// </summary>
    void Call();

    /// <summary>
    /// Sends every follower with the prophet back to their own affairs.
    /// </summary>
    void Dismiss();

    /// <summary>
    /// Moves those with the prophet after him.
    /// </summary>
    /// <param name="minutes">Game minutes that passed.</param>
    void Update(double minutes);
}

/// <inheritdoc />
internal sealed class Entourage(IGameSession session, ITownLife life, ITimetable timetable, IFlock flock) : IEntourage
{
    // How far apart the ranks stand, and how wide.
    private readonly float rank = 1.1f;
    private readonly float breadth = 0.8f;
    // The closest two of them may stand to each other, or to the prophet.
    private readonly float apart = 0.85f;
    // How far from where they were last sent a follower's place can move before they are sent again.
    private readonly float slack = 1.4f;
    private readonly Dictionary<int, Vector2> sent = [];
    private Vector2 heading = Facing.SouthEast.Step;
    private Vector2 last;
    private GameState? known;

    /// <inheritdoc />
    public int Count => Members().Count();

    /// <inheritdoc />
    public int Callable => session.State.Followers.Count(Available);

    /// <inheritdoc />
    public string? Refusal()
    {
        Person prophet = session.State.Prophet;
        if (!flock.Free(prophet))
        {
            return "You cannot call anybody just now.";
        }

        return Callable == 0 ? "Nobody is free to come: the faithful are at their duties, away on missions, asleep or hurt." : null;
    }

    /// <inheritdoc />
    public void Call()
    {
        if (Refusal() is not null)
        {
            return;
        }

        foreach (Person follower in session.State.Followers.Where(Available))
        {
            follower.Entourage = true;
            follower.Outside = false;
        }
    }

    /// <inheritdoc />
    public void Dismiss()
    {
        foreach (Person follower in session.State.Followers.Where(follower => follower.Entourage))
        {
            Release(follower);
        }
    }

    /// <inheritdoc />
    public void Update(double minutes)
    {
        Person prophet = session.State.Prophet;
        if (known != session.State)
        {
            known = session.State;
            sent.Clear();
            last = prophet.Position;
        }

        if (prophet.Position.DistanceTo(last) > 0.05f)
        {
            heading = (prophet.Position - last).Normalized();
            last = prophet.Position;
        }

        foreach (Person follower in session.State.Followers.Where(follower => follower.Entourage && !Available(follower, true)).ToList())
        {
            Release(follower);
        }

        if (prophet.Mission != 0 || prophet.JailedUntil > session.State.Minutes)
        {
            return;
        }

        List<Person> members = [.. Members().OrderBy(member => member.Id)];
        Site? indoors = prophet.At >= 0 && !prophet.IsMoving && !session.Town.Sites[prophet.At].Type.Outdoor ? session.Town.Sites[prophet.At] : null;
        List<Vector2> taken = [prophet.Position];
        foreach ((Person member, int index) in members.Select((member, index) => (member, index)))
        {
            if (indoors is not null)
            {
                if (member.Goal != indoors.Id || (member.At != indoors.Id && !member.IsMoving))
                {
                    life.Send(member, indoors.Id, Activity.Waiting);
                    sent.Remove(member.Id);
                }

                continue;
            }

            Vector2 place = Station(prophet, index, taken);
            taken.Add(place);
            bool settled = !member.IsMoving && member.At < 0 && member.Position.DistanceTo(place) <= slack * 0.5f;
            if (settled || (sent.TryGetValue(member.Id, out Vector2 before) && member.IsMoving && before.DistanceTo(place) <= slack))
            {
                continue;
            }

            life.Send(member, place, Activity.Waiting);
            sent[member.Id] = place;
        }
    }

    private IEnumerable<Person> Members()
        => session.State.Followers.Where(follower => follower.Entourage);

    // Somebody who is free, awake and not already at a duty may come; one already with him stays until something takes them.
    private bool Available(Person person)
        => Available(person, false);

    private bool Available(Person person, bool staying)
        => person.IsFollower && !person.Gone && flock.Free(person) && person.Doing is null && !person.Attending && !person.Engaged
            && (staying || !person.Entourage) && !timetable.Asleep(person, session.State.Minutes);

    private void Release(Person follower)
    {
        follower.Entourage = false;
        sent.Remove(follower.Id);
        if (follower.Doing is null && follower.Mission == 0)
        {
            follower.Goal = -1;
        }
    }

    // Two abreast behind the prophet, each rank a little farther back than the last; where open ground or a
    // narrow way would pile somebody onto another, the nearest clear spot behind him is taken instead.
    private Vector2 Station(Person prophet, int index, List<Vector2> taken)
    {
        int row = (index / 2) + 1;
        Vector2 aside = new(-heading.Y, heading.X);
        Vector2 spot = prophet.Position - (heading * rank * row) + (aside * (index % 2 == 0 ? -breadth : breadth));
        TownMap town = session.Town;
        Vector2 wanted = town.Walkable(GridCell.At(spot)) ? spot : town.Nearest(spot);
        if (Clear(wanted, taken))
        {
            return wanted;
        }

        for (float radius = 0.5f; radius <= 6f; radius += 0.5f)
        {
            Vector2? best = null;
            for (int step = 0; step < 12; step++)
            {
                Vector2 candidate = wanted + (Vector2.FromAngle(step * Mathf.Tau / 12) * radius);
                if (town.Walkable(GridCell.At(candidate)) && Clear(candidate, taken) && (best is null || candidate.DistanceTo(spot) < best.Value.DistanceTo(spot)))
                {
                    best = candidate;
                }
            }

            if (best is not null)
            {
                return best.Value;
            }
        }

        return wanted;
    }

    private bool Clear(Vector2 spot, List<Vector2> taken)
        => taken.All(other => other.DistanceTo(spot) >= apart);
}
