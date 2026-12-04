namespace Markwardt.CultManager;

/// <summary>
/// Walks a group across town together: the leader ahead and the rest two abreast behind, keeping station.
/// Columns are not saved.
/// </summary>
internal interface IMarches
{
    /// <summary>
    /// Tells whether a column is on the move.
    /// </summary>
    /// <param name="key">Whose it is.</param>
    /// <returns>Whether it is.</returns>
    bool Underway(int key);

    /// <summary>
    /// Gets where each of a column stands before it sets off.
    /// </summary>
    /// <param name="from">Where the leader stands.</param>
    /// <param name="to">Where they are going.</param>
    /// <param name="count">How many, the leader included.</param>
    /// <returns>Their places, the leader's first.</returns>
    List<Place> Muster(Vector2 from, Vector2 to, int count);

    /// <summary>
    /// Sets a column off.
    /// </summary>
    /// <param name="key">Whose it is.</param>
    /// <param name="column">The walkers, the leader first.</param>
    /// <param name="to">Where they are going.</param>
    /// <param name="site">The place they are bound for.</param>
    void Begin(int key, IReadOnlyList<Person> column, Vector2 to, int site);

    /// <summary>
    /// Moves every column on. One whose leader has arrived breaks up.
    /// </summary>
    /// <param name="minutes">Game minutes that passed.</param>
    void Update(double minutes);

    /// <summary>
    /// Breaks a column up where it is.
    /// </summary>
    /// <param name="key">Whose it is.</param>
    void End(int key);
}

/// <inheritdoc />
internal sealed class Marches : IMarches
{
    private readonly float rank = 0.9f;
    private readonly float breadth = 0.42f;
    private readonly Dictionary<int, March> marches = [];
    private readonly IGameSession session;
    private readonly IPathFinder paths;
    private readonly ITownLife life;
    private readonly IGameClock clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="Marches"/> class.
    /// </summary>
    /// <param name="session">The game.</param>
    /// <param name="paths">Routes.</param>
    /// <param name="life">Walking.</param>
    /// <param name="clock">Time.</param>
    public Marches(IGameSession session, IPathFinder paths, ITownLife life, IGameClock clock)
    {
        this.session = session;
        this.paths = paths;
        this.life = life;
        this.clock = clock;
        session.Started += marches.Clear;
    }

    /// <inheritdoc />
    public bool Underway(int key)
        => marches.ContainsKey(key);

    /// <inheritdoc />
    public List<Place> Muster(Vector2 from, Vector2 to, int count)
    {
        List<Vector2> route = Route(from, to);
        return [.. Enumerable.Range(0, count).Select(index => Station(route, index, 0))];
    }

    /// <inheritdoc />
    public void Begin(int key, IReadOnlyList<Person> column, Vector2 to, int site)
    {
        March march = new() { Column = [.. column], Route = Route(column[0].Position, to) };
        foreach (Person person in march.Column)
        {
            person.Path = new Queue<Vector2>([to]);
            person.Goal = site;
            person.At = -1;
            person.Halted = false;
            person.Led = true;
        }

        marches[key] = march;
    }

    /// <inheritdoc />
    public void Update(double minutes)
    {
        float seconds = (float)(minutes / clock.Rate);
        foreach ((int key, March march) in marches.ToList())
        {
            foreach (Person gone in march.Column.Where(person => !person.Led || person.Mission == 0 || person.JailedUntil > session.State.Minutes).ToList())
            {
                gone.Led = false;
                march.Column.Remove(gone);
            }

            if (march.Column.Count == 0)
            {
                marches.Remove(key);
                continue;
            }

            march.Covered = Math.Min(march.Length, march.Covered + (seconds * march.Column.Min(life.Pace)));
            for (int index = 0; index < march.Column.Count; index++)
            {
                Person person = march.Column[index];
                Place place = Station(march.Route, index, march.Covered);
                // Whoever has not moved off yet keeps facing the way they stood.
                if (person.Position.DistanceTo(place.Position) > 0.001f)
                {
                    person.Position = place.Position;
                    person.Facing = place.Facing;
                }
            }

            if (march.Covered >= march.Length)
            {
                End(key);
            }
        }
    }

    /// <inheritdoc />
    public void End(int key)
    {
        if (!marches.Remove(key, out March? march))
        {
            return;
        }

        // Each walks the last few steps to their own place from where the column left them.
        foreach (Person person in march.Column.Where(person => person.Led))
        {
            person.Led = false;
            person.Path.Clear();
            person.Goal = -1;
        }
    }

    private List<Vector2> Route(Vector2 from, Vector2 to)
    {
        List<Vector2> route = [from, .. paths.Find(session.Town, GridCell.At(from), GridCell.At(to)).Select(cell => cell.Center)];
        if (route.Count > 1)
        {
            route[^1] = to;
        }
        else
        {
            route.Add(to);
        }

        return route;
    }

    // Where one of the column is when its head has covered so far.
    private Place Station(List<Vector2> route, int index, float covered)
    {
        float along = covered - (((index + 1) / 2) * rank);
        Vector2 heading = (Along(route, along + 0.6f) - Along(route, along - 0.6f)).Normalized();
        Vector2 middle = Along(route, along);
        Vector2 aside = new Vector2(-heading.Y, heading.X) * (index == 0 ? 0 : index % 2 == 1 ? -breadth : breadth);
        Vector2 spot = Open(middle + aside) ? middle + aside : Open(middle) ? middle : route[0];
        return new Place(spot, heading.ToFacing());
    }

    // A point so far along the line; before its start it runs on backward, and it stops at its end.
    private Vector2 Along(List<Vector2> route, float distance)
    {
        if (distance < 0)
        {
            Vector2 first = route.Skip(1).FirstOrDefault(point => point.DistanceTo(route[0]) > 0.01f, route[0] + Vector2.Down);
            return route[0] + ((route[0] - first).Normalized() * -distance);
        }

        for (int i = 1; i < route.Count; i++)
        {
            float length = route[i - 1].DistanceTo(route[i]);
            if (distance <= length && length > 0)
            {
                return route[i - 1].Lerp(route[i], distance / length);
            }

            distance -= length;
        }

        return route[^1];
    }

    private bool Open(Vector2 spot)
        => session.Town.Walkable(GridCell.At(spot));
}
