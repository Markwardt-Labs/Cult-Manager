namespace Markwardt.CultManager;

/// <summary>
/// Chooses the very spot somebody works a duty from.
/// </summary>
internal interface IDutyPosts
{
    /// <summary>
    /// Gets the spot, choosing one the first time and keeping to it while the place is the same.
    /// </summary>
    /// <param name="worker">Who.</param>
    /// <param name="duty">Their duty.</param>
    /// <param name="site">Where it is done.</param>
    /// <returns>Where they stand and the way they face; the door when it is done indoors.</returns>
    Place Of(Person worker, DutyDefinition duty, Site site);
}

/// <inheritdoc />
internal sealed class DutyPosts(IGameSession session, IFormations formations, ISpots spots) : IDutyPosts
{
    // Before a door and to either side of it, nearest first.
    private readonly Vector2[] doorways = [new(0, 1), new(-2, 1), new(2, 1), new(-1, 2), new(1, 2), new(-3, 2), new(3, 2)];

    /// <inheritdoc />
    public Place Of(Person worker, DutyDefinition duty, Site site)
    {
        Labor labor = worker.Labor;
        if (labor.PostSite != site.Id)
        {
            Place chosen = Choose(worker, duty, site);
            (labor.PostSite, labor.PostX, labor.PostY, labor.PostFacing) = (site.Id, chosen.Position.X, chosen.Position.Y, chosen.Facing);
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

    // Beside one of the things the work is done at, facing it.
    private Place? Next(Person worker, DutyDefinition duty, Site site, List<Vector2> taken)
    {
        Vector2 middle = site.Type.Outdoor ? site.Center : site.Entrance.Center;
        List<Place> places =
        [
            .. session.Town.Props
                .Where(prop => duty.Beside.Contains(prop.Kind) && Around(site, prop.Cell))
                .OrderBy(prop => prop.Cell.Center.DistanceSquaredTo(middle))
                .Select(prop => Front(prop))
                .OfType<Place>()
                .Where(place => taken.All(other => other.DistanceTo(place.Position) >= 0.7f)),
        ];
        // Several at one place spread over what there is.
        return places.Count == 0 ? null : places[worker.Id % Math.Min(3, places.Count)];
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
        => cell.X >= site.Origin.X - 2 && cell.Y >= site.Origin.Y - 2 && cell.X < site.Origin.X + site.Type.Width + 3 && cell.Y < site.Origin.Y + site.Type.Depth + 3;
}
