namespace Markwardt.CultManager;

/// <summary>
/// Says where somebody stands at a place.
/// </summary>
internal interface ISpots
{
    /// <summary>
    /// Gets where a place gathers: where a speaker stands, or the middle of a ring.
    /// </summary>
    /// <param name="site">The place.</param>
    /// <returns>The spot, in fractional cells.</returns>
    Vector2 Grounds(Site site);

    /// <summary>
    /// Gets where others out of doors at a place stand or are heading.
    /// </summary>
    /// <param name="site">The place.</param>
    /// <param name="except">Somebody to leave out.</param>
    /// <returns>The spots, free to add to.</returns>
    List<Vector2> Taken(int site, Person except);

    /// <summary>
    /// Chooses where somebody going about their day will stand.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="site">Where.</param>
    /// <param name="activity">What for.</param>
    /// <returns>The place; a building's door when they are going in.</returns>
    Place Arrive(Person person, Site site, Activity activity);

    /// <summary>
    /// Chooses where somebody busy outside a building will stand.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="site">The building.</param>
    /// <param name="activity">What for.</param>
    /// <returns>A place on the ground before it, off the road.</returns>
    Place Yard(Person person, Site site, Activity activity);

    /// <summary>
    /// Gets where somebody sits on the bench in the cell they are in.
    /// </summary>
    /// <param name="position">Where they are.</param>
    /// <returns>The seat, or null where there is no bench.</returns>
    Vector2? Seat(Vector2 position);
}

/// <inheritdoc />
internal sealed class Spots(IGameSession session, IFormations formations) : ISpots
{
    // From the middle of the cell, on the plank in front of the backrest; benches all face the same way.
    private readonly Vector2 plank = new(0, 0.15f);
    private readonly HashSet<GridCell> benches = [];
    private readonly (int X, int Y)[] sides = [(1, 0), (-1, 0), (0, 1), (0, -1)];
    private TownMap? surveyed;

    /// <inheritdoc />
    public Vector2 Grounds(Site site)
        => site.Kind switch
        {
            // Before the soapbox, leaving room for those who stand behind whoever speaks.
            SiteKind.TownSquare => site.Origin.Center + new Vector2(19.8f, 13.4f),
            // Where the paths cross.
            SiteKind.Park => site.Origin.Center + new Vector2(14, 14),
            SiteKind.Cemetery => site.Origin.Center + new Vector2(4, 6),
            SiteKind.Billboard => site.Origin.Center + new Vector2(1.5f, 2),
            _ => site.Entrance.Center + new Vector2(0, 2),
        };

    /// <inheritdoc />
    public List<Vector2> Taken(int site, Person except)
        => [.. session.State.People
            .Where(other => other != except && !other.Gone && other.Goal == site && Shown(other, session.Town.Sites[site]))
            .Select(other => other.Path.Count > 0 ? other.Path.Last() : other.Position)];

    /// <inheritdoc />
    public Place Arrive(Person person, Site site, Activity activity)
    {
        Facing idle = person.Id % 2 == 0 ? Facing.SouthWest : Facing.SouthEast;
        if (!site.Type.Outdoor)
        {
            // A patrol stands about outside rather than going in.
            if (activity == Activity.Patrolling)
            {
                Vector2 beside = site.Entrance.Center + new Vector2((person.Id % 5) - 2, person.Id % 2);
                return new Place(formations.Claim(beside, Taken(site.Id, person)), idle);
            }

            return new Place(site.Entrance.Center, Facing.SouthWest);
        }

        List<Vector2> taken = Taken(site.Id, person);
        if (activity == Activity.Praying && Grave(person, site, taken) is Place grave)
        {
            return grave;
        }

        if (activity == Activity.Gathering)
        {
            List<Person> faithful = [.. session.State.Followers];
            List<Place> ring = formations.Ring(Grounds(site), Math.Max(6, faithful.Count), []);
            return ring[Math.Max(0, faithful.IndexOf(person)) % ring.Count];
        }

        if (activity is Activity.Relaxing or Activity.Eating && person.Id % 3 == 0 && Bench(person, site, taken) is Place bench)
        {
            return bench;
        }

        if (activity is Activity.Relaxing or Activity.Eating or Activity.Shopping && person.Id % 3 != 0 && Company(person, site, taken) is Place company)
        {
            return company;
        }

        return new Place(formations.Claim(Somewhere(person, site), taken), idle);
    }

    /// <inheritdoc />
    public Place Yard(Person person, Site site, Activity activity)
    {
        List<Vector2> taken = Taken(site.Id, person);
        if (activity == Activity.Relaxing && Company(person, site, taken) is Place company)
        {
            return company;
        }

        // The doorstep is kept clear for those coming and going.
        List<Vector2> ground = [.. Enumerable.Range(0, 3)
            .SelectMany(row => Enumerable.Range(-1, site.Type.Width + 2).Where(column => row > 0 || Math.Abs(column - site.Type.Door) > 1).Select(column => site.Origin.Offset(column, site.Type.Depth + row)))
            .Where(cell => session.Town.Walkable(cell) && !Road(session.Town.GroundAt(cell)))
            .Select(cell => cell.Center)];
        Vector2 wanted = ground.Count == 0 ? site.Entrance.Center : ground[(int)((uint)((person.Id * 31) + ((int)activity * 7)) % (uint)ground.Count)];
        Facing facing = activity == Activity.Praying ? Facing.NorthEast : person.Id % 2 == 0 ? Facing.SouthWest : Facing.SouthEast;
        return new Place(formations.Claim(wanted, taken), facing);
    }

    /// <inheritdoc />
    public Vector2? Seat(Vector2 position)
    {
        if (surveyed != session.Town)
        {
            surveyed = session.Town;
            benches.Clear();
            benches.UnionWith(session.Town.Props.Where(prop => prop.Kind == PropKind.Bench).Select(prop => prop.Cell));
        }

        GridCell cell = GridCell.At(position);
        return benches.Contains(cell) ? new Vector2(cell.X, cell.Y) + plank : null;
    }

    // A bench with nobody on it.
    private Place? Bench(Person person, Site site, List<Vector2> taken)
    {
        List<Vector2> free = [.. session.Town.Props
            .Where(prop => prop.Kind == PropKind.Bench && site.Contains(prop.Cell) && sides.Any(side => session.Town.Walkable(prop.Cell.Offset(side.X, side.Y))))
            .Select(prop => new Vector2(prop.Cell.X, prop.Cell.Y) + plank)
            .Where(seat => taken.All(spot => spot.DistanceTo(seat) >= 0.7f))];
        return free.Count == 0 ? null : new Place(free[person.Id * 7 % free.Count], Facing.SouthWest);
    }

    private bool Road(Ground ground)
        => ground is Ground.Asphalt or Ground.YellowSouth or Ground.YellowEast or Ground.DashSouth or Ground.DashEast or Ground.CrossingX or Ground.CrossingY;

    private bool Shown(Person person, Site site)
        => site.Type.Outdoor || person.IsProphet || person.Outside || person.Activity == Activity.Patrolling;

    private Vector2 Somewhere(Person person, Site site)
    {
        Random random = new((person.Id * 7919) + site.Id);
        for (int attempt = 0; attempt < 30; attempt++)
        {
            GridCell cell = site.Origin.Offset(random.Next(site.Type.Width), random.Next(site.Type.Depth));
            if (session.Town.Walkable(cell))
            {
                return cell.Center;
            }
        }

        return site.Entrance.Center;
    }

    // Before a headstone, facing it.
    private Place? Grave(Person person, Site site, List<Vector2> taken)
    {
        List<Vector2> graves = [.. session.Town.Props
            .Where(prop => prop.Kind is PropKind.Gravestone1 or PropKind.Gravestone2 && site.Contains(prop.Cell))
            .Select(prop => prop.Cell.Offset(0, 1).Center)
            .Where(front => session.Town.Walkable(GridCell.At(front)) && taken.All(other => other.DistanceTo(front) >= 0.7f))];
        return graves.Count == 0 ? null : new Place(graves[person.Id * 7 % graves.Count], Facing.NorthEast);
    }

    // Beside somebody who is there on their own, to pass the time of day.
    private Place? Company(Person person, Site site, List<Vector2> taken)
    {
        foreach (Person other in session.State.People.Where(other => other != person && other.IsFollower == person.IsFollower && !other.IsProphet && !other.Gone && other.Goal == site.Id
            && other.Mission == 0 && other.Activity is Activity.Relaxing or Activity.Eating or Activity.Shopping))
        {
            Vector2 at = other.Path.Count > 0 ? other.Path.Last() : other.Position;
            if (taken.Count(spot => spot.DistanceTo(at) < 1.3f) != 1)
            {
                continue;
            }

            foreach (Facing way in new[] { Facing.SouthEast, Facing.SouthWest, Facing.NorthWest, Facing.NorthEast })
            {
                Vector2 beside = at + way.Step;
                if (session.Town.Walkable(GridCell.At(beside)) && taken.All(spot => spot.DistanceTo(beside) >= 0.9f))
                {
                    return new Place(beside, (at - beside).ToFacing());
                }
            }
        }

        return null;
    }
}
