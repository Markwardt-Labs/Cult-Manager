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
    private readonly int limit = 12000;
    private readonly (int X, int Y)[] steps = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];
    private readonly PriorityQueue<int, float> open = new();
    private TownMap? surveyed;
    private float[] efforts = [];
    private int[] reached = [];
    private float[] costs = [];
    private int[] previous = [];
    private int search;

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
        if (!map.Has(from) || !map.Has(to))
        {
            return [to];
        }

        Survey(map);
        int width = map.Width;
        int height = map.Height;
        int start = (from.Y * width) + from.X;
        int goal = (to.Y * width) + to.X;
        // On the city's large map a slightly hurried search finds a nearly as good way in a fraction of the time.
        float eagerness = map.Quarters.Count > 0 ? 1.5f : 1f;
        // What the last search wrote is told apart by its number, so nothing need be cleared.
        search++;
        (reached[start], costs[start], previous[start]) = (search, 0f, start);
        open.Clear();
        open.Enqueue(start, 0f);
        while (open.TryDequeue(out int here, out _))
        {
            if (here == goal)
            {
                break;
            }

            int column = here % width;
            int row = here / width;
            float cost = costs[here];
            foreach ((int x, int y) in steps)
            {
                int nextColumn = column + x;
                int nextRow = row + y;
                if ((uint)nextColumn >= (uint)width || (uint)nextRow >= (uint)height)
                {
                    continue;
                }

                int there = (nextRow * width) + nextColumn;
                // A diagonal step may not cut the corner of anything solid.
                if ((there != goal && efforts[there] <= 0f) || (x != 0 && y != 0 && (efforts[here + x] <= 0f || efforts[here + (y * width)] <= 0f)))
                {
                    continue;
                }

                // The goal may be somewhere solid, which costs no more than grass to step into.
                float effort = efforts[there] > 0f ? efforts[there] : Effort(map.GroundAt(to));
                float total = cost + (effort * (x != 0 && y != 0 ? 1.414f : 1f));
                if (reached[there] == search && costs[there] <= total)
                {
                    continue;
                }

                (reached[there], costs[there], previous[there]) = (search, total, here);
                int dx = Math.Abs(nextColumn - to.X);
                int dy = Math.Abs(nextRow - to.Y);
                open.Enqueue(there, total + (eagerness * (Math.Max(dx, dy) + (0.414f * Math.Min(dx, dy)))));
            }
        }

        if (reached[goal] != search)
        {
            // Nowhere to go but straight: better a walker through a wall than one stuck for ever.
            return [to];
        }

        List<GridCell> path = [];
        for (int step = goal; step != start; step = previous[step])
        {
            path.Add(new(step % width, step / width));
        }

        path.Reverse();
        return path;
    }

    // A town never changes once planned, so what each cell costs to walk is worked out once, 0 being solid.
    private void Survey(TownMap map)
    {
        if (surveyed == map)
        {
            return;
        }

        surveyed = map;
        int cells = map.Width * map.Height;
        efforts = new float[cells];
        (reached, costs, previous) = (new int[cells], new float[cells], new int[cells]);
        for (int index = 0; index < cells; index++)
        {
            GridCell cell = new(index % map.Width, index / map.Width);
            efforts[index] = map.Walkable(cell) ? Effort(map.GroundAt(cell)) : 0f;
        }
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
