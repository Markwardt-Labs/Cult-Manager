namespace Markwardt.CultManager;

/// <summary>
/// Chooses the very spot somebody works a duty from.
/// </summary>
internal interface IDutyPosts
{
    /// <summary>
    /// Gets the spot, choosing one the first time and keeping to it while the place is the same. Work done beside
    /// things moves on to another of them after an hour.
    /// </summary>
    /// <param name="worker">Who.</param>
    /// <param name="duty">Their duty.</param>
    /// <param name="site">Where it is done.</param>
    /// <returns>Where they stand and the way they face; the door when it is done indoors.</returns>
    Place Of(Person worker, DutyDefinition duty, Site site);
}

/// <inheritdoc />
internal sealed class DutyPosts(IGameSession session, IFormations formations, ISpots spots, ITownPlanner planner) : IDutyPosts
{
    // Before a door and to either side of it, nearest first.
    private readonly Vector2[] doorways = [new(0, 1), new(-2, 1), new(2, 1), new(-1, 2), new(1, 2), new(-3, 2), new(3, 2)];
    private readonly List<(GridCell Cell, bool AlongX)> pavements = [];
    // Cells along the line of sight over which a building's walls reach.
    private readonly int screened = 7;
    // Game minutes spent at one of the things before moving on to the next.
    private readonly double stint = 60;
    // How far from a place's edge, and how many of the nearest, count as its own.
    private readonly int reach = 8;
    private readonly int nearby = 4;
    private TownMap? surveyed;

    /// <inheritdoc />
    public Place Of(Person worker, DutyDefinition duty, Site site)
    {
        Labor labor = worker.Labor;
        if (labor.PostSite != site.Id)
        {
            Place chosen = Choose(worker, duty, site);
            (labor.PostSite, labor.PostX, labor.PostY, labor.PostFacing, labor.PostWorked) = (site.Id, chosen.Position.X, chosen.Position.Y, chosen.Facing, labor.Worked);
        }
        else if (duty.Beside.Count > 0 && labor.Worked - labor.PostWorked >= stint)
        {
            labor.PostWorked = labor.Worked;
            if (Next(worker, duty, site, spots.Taken(site.Id, worker), new Vector2(labor.PostX, labor.PostY)) is Place moved)
            {
                (labor.PostX, labor.PostY, labor.PostFacing) = (moved.Position.X, moved.Position.Y, moved.Facing);
            }
        }

        return new Place(new Vector2(labor.PostX, labor.PostY), labor.PostFacing);
    }

    private Place Choose(Person worker, DutyDefinition duty, Site site)
    {
        if (!site.Type.Outdoor && !duty.Outside)
        {
            return new Place(site.Entrance.Center, Facing.SouthWest);
        }

        List<Vector2> taken = spots.Taken(site.Id, worker);
        if (duty.Sidewalk && (!site.Type.Outdoor || duty.Kind == DutyKind.Beg) && Pavement(site, taken) is Place pavement)
        {
            return pavement;
        }

        if (duty.Beside.Count > 0 && Next(worker, duty, site, taken) is Place beside)
        {
            return beside;
        }

        if (duty.Kind == DutyKind.Sermon)
        {
            return new Place(formations.Claim(spots.Grounds(site), taken), Facing.SouthEast);
        }

        if (!site.Type.Outdoor)
        {
            // Whoever knocks faces the door; the rest face the street.
            Vector2 door = site.Entrance.Center;
            Vector2 wanted = door + doorways.FirstOrDefault(offset => session.Town.Walkable(GridCell.At(door + offset)) && taken.All(other => other.DistanceTo(door + offset) >= 0.7f), doorways[0]);
            return new Place(formations.Claim(wanted, taken), duty.Kind == DutyKind.DoorKnocking ? Facing.NorthEast : Facing.SouthWest);
        }

        Place open = spots.Arrive(worker, site, Activity.Mission);
        return open;
    }

    // The stretch of street sidewalk with room nearest the front door (or, for open ground, its edge), looking
    // along it, so that whoever comes up stands on it too.
    private Place? Pavement(Site site, List<Vector2> taken)
    {
        Survey();
        Vector2 door = site.Entrance.Center;
        return pavements
            .Where(pavement => taken.All(other => other.DistanceTo(pavement.Cell.Center) >= 2f))
            .OrderBy(pavement => site.Type.Outdoor ? Gap(site, pavement.Cell) : 0)
            .ThenBy(pavement => pavement.Cell.Center.DistanceSquaredTo(door))
            .Select(pavement => (Place?)new Place(pavement.Cell.Center, pavement.AlongX ? Facing.SouthEast : Facing.SouthWest))
            .FirstOrDefault();
    }

    // How far a cell lies from the footprint of a place.
    private int Gap(Site site, GridCell cell)
        => Math.Max(0, Math.Max(site.Origin.X - cell.X, cell.X - (site.Origin.X + site.Type.Width - 1)))
            + Math.Max(0, Math.Max(site.Origin.Y - cell.Y, cell.Y - (site.Origin.Y + site.Type.Depth - 1)));

    // Every clear cell of sidewalk along a street, leaving out the corners where streets cross.
    private void Survey()
    {
        TownMap town = session.Town;
        if (surveyed == town)
        {
            return;
        }

        surveyed = town;
        pavements.Clear();
        HashSet<GridCell> cluttered = [.. town.Props.Select(prop => prop.Cell)];
        foreach (Street street in planner.Streets)
        {
            int[] strips = [street.Start, street.Start + 1, street.End - 2, street.End - 1];
            int length = street.AlongX ? town.Width : town.Height;
            List<Street> crossings = [.. planner.Streets.Where(other => other.AlongX != street.AlongX)];
            foreach (int along in Enumerable.Range(0, length).Where(along => !crossings.Any(other => along >= other.Start && along < other.End)))
            {
                pavements.AddRange(strips
                    .Select(across => street.AlongX ? new GridCell(along, across) : new GridCell(across, along))
                    .Where(cell => town.Walkable(cell) && town.GroundAt(cell) == Ground.Sidewalk && !cluttered.Contains(cell) && !Hidden(cell))
                    .Select(cell => (cell, street.AlongX)));
            }
        }
    }

    // Whether a building stands in front of a cell as the town is looked at, near enough to hide who stands there.
    private bool Hidden(GridCell cell)
        => Enumerable.Range(1, screened).Any(step => session.Town.SiteAt(cell.Offset(step, step)) is { Type.Outdoor: false });

    // Beside one of the things the work is done at, facing it. Somebody already at one is sent on to the next free
    // one round the nearest few; otherwise several at one place spread over what there is.
    private Place? Next(Person worker, DutyDefinition duty, Site site, List<Vector2> taken, Vector2? leaving = null)
    {
        Vector2 middle = site.Type.Outdoor ? site.Center : site.Entrance.Center;
        List<Place> places =
        [
            .. session.Town.Props
                .Where(prop => duty.Beside.Contains(prop.Kind) && Around(site, prop.Cell))
                .OrderBy(prop => Gap(site, prop.Cell))
                .ThenBy(prop => prop.Cell.Center.DistanceSquaredTo(middle))
                .Select(prop => Front(prop))
                .OfType<Place>(),
        ];
        bool Free(Place place)
            => taken.All(other => other.DistanceTo(place.Position) >= 0.7f);

        if (leaving is not Vector2 from)
        {
            List<Place> free = [.. places.Where(Free)];
            return free.Count == 0 ? null : free[worker.Id % Math.Min(3, free.Count)];
        }

        places = [.. places.Take(nearby)];
        int current = places.FindIndex(place => place.Position.DistanceTo(from) < 0.2f);
        return Enumerable.Range(1, places.Count)
            .Select(step => places[(current + step + places.Count) % places.Count])
            .Where(place => place.Position.DistanceTo(from) >= 0.2f && Free(place))
            .Select(place => (Place?)place)
            .FirstOrDefault();
    }

    private Place? Front(Prop prop)
    {
        GridCell below = prop.Cell.Offset(0, prop.Kind.Depth);
        GridCell right = prop.Cell.Offset(prop.Kind.Width, 0);
        return session.Town.Walkable(below) ? new Place(below.Center, Facing.NorthEast)
            : session.Town.Walkable(right) ? new Place(right.Center, Facing.NorthWest)
            : null;
    }

    private bool Around(Site site, GridCell cell)
        => cell.X >= site.Origin.X - reach && cell.Y >= site.Origin.Y - reach && cell.X < site.Origin.X + site.Type.Width + reach + 1 && cell.Y < site.Origin.Y + site.Type.Depth + reach + 1;
}
