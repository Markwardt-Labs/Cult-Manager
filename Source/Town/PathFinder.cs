namespace Markwardt.CultManager;

/// <summary>
/// Finds the way a walker takes across town, keeping to sidewalks and crosswalks where that is not
/// much longer.
/// </summary>
internal interface IPathFinder
{
    /// <summary>
    /// Finds a route.
    /// </summary>
    /// <param name="map">The town.</param>
    /// <param name="from">Where to start.</param>
    /// <param name="to">Where to end.</param>
    /// <returns>The cells to walk through after the start, ending at the goal; empty when already there.</returns>
    IReadOnlyList<GridCell> Find(TownMap map, GridCell from, GridCell to);
}

/// <inheritdoc />
internal sealed class PathFinder : IPathFinder
{
    private readonly Dictionary<(TownMap Map, GridCell From, GridCell To), IReadOnlyList<GridCell>> known = [];
    private readonly int limit = 4000;

    /// <inheritdoc />
    public IReadOnlyList<GridCell> Find(TownMap map, GridCell from, GridCell to)
    {
        if (from == to)
        {
            return [];
        }

        if (known.TryGetValue((map, from, to), out IReadOnlyList<GridCell>? path))
        {
            return path;
        }

        path = Search(map, from, to);
        if (known.Count >= limit)
        {
            known.Clear();
        }

        known[(map, from, to)] = path;
        return path;
    }

    private IReadOnlyList<GridCell> Search(TownMap map, GridCell from, GridCell to)
    {
        PriorityQueue<GridCell, float> open = new();
        Dictionary<GridCell, (GridCell Previous, float Cost)> seen = new() { [from] = (from, 0f) };
        open.Enqueue(from, 0f);
        Span<(int X, int Y)> steps = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];
        while (open.TryDequeue(out GridCell current, out _))
        {
            if (current == to)
            {
                break;
            }

            float cost = seen[current].Cost;
            foreach ((int x, int y) in steps)
            {
                GridCell next = current.Offset(x, y);
                if (!map.Has(next) || (next != to && !map.Walkable(next)))
                {
                    continue;
                }

                // A diagonal step may not cut the corner of anything solid.
                if (x != 0 && y != 0 && (!map.Walkable(current.Offset(x, 0)) || !map.Walkable(current.Offset(0, y))))
                {
                    continue;
                }

                float total = cost + (Effort(map.GroundAt(next)) * (x != 0 && y != 0 ? 1.414f : 1f));
                if (seen.TryGetValue(next, out (GridCell Previous, float Cost) old) && old.Cost <= total)
                {
                    continue;
                }

                seen[next] = (current, total);
                int dx = Math.Abs(next.X - to.X);
                int dy = Math.Abs(next.Y - to.Y);
                open.Enqueue(next, total + Math.Max(dx, dy) + (0.414f * Math.Min(dx, dy)));
            }
        }

        if (!seen.ContainsKey(to))
        {
            // Nowhere to go but straight: better a walker through a wall than one stuck for ever.
            return [to];
        }

        List<GridCell> path = [];
        for (GridCell step = to; step != from; step = seen[step].Previous)
        {
            path.Add(step);
        }

        path.Reverse();
        return path;
    }

    private float Effort(Ground ground)
        => ground switch
        {
            Ground.Sidewalk or Ground.Plaza or Ground.Path or Ground.CrossingX or Ground.CrossingY => 1f,
            Ground.Asphalt or Ground.YellowSouth or Ground.YellowEast or Ground.DashSouth or Ground.DashEast => 3.5f,
            Ground.Water => 20f,
            _ => 1.4f,
        };
}
