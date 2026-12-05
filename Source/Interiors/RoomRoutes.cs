namespace Markwardt.CultManager;

/// <summary>
/// Finds the way across a floor, around the furniture and through the doorways.
/// </summary>
internal interface IRoomRoutes
{
    /// <summary>
    /// Finds the way between two positions. The cells at either end may be furniture, as a chair is.
    /// </summary>
    /// <param name="floor">The floor.</param>
    /// <param name="from">The start, in cells.</param>
    /// <param name="to">The end, in cells.</param>
    /// <returns>The positions to walk through after the start, ending at the end, or null if there is no way.</returns>
    IReadOnlyList<Vector2>? Find(FloorPlan floor, Vector2 from, Vector2 to);
}

/// <inheritdoc />
internal sealed class RoomRoutes : IRoomRoutes
{
    private readonly Vector2I[] steps = [Vector2I.Right, Vector2I.Down, Vector2I.Left, Vector2I.Up];

    /// <inheritdoc />
    public IReadOnlyList<Vector2>? Find(FloorPlan floor, Vector2 from, Vector2 to)
    {
        Vector2I start = Cell(floor, from);
        Vector2I end = Cell(floor, to);
        Dictionary<Vector2I, Vector2I> back = new() { [start] = start };
        Queue<Vector2I> open = new([start]);
        while (open.Count > 0 && !back.ContainsKey(end))
        {
            Vector2I cell = open.Dequeue();
            foreach (Vector2I next in steps.Select(step => cell + step))
            {
                if (!back.ContainsKey(next) && floor.Has(next) && floor.Joined(cell, next) && (next == end || floor.Free(next)))
                {
                    back[next] = cell;
                    open.Enqueue(next);
                }
            }
        }

        if (!back.ContainsKey(end))
        {
            return null;
        }

        List<Vector2> way = [to];
        for (Vector2I cell = back[end]; cell != start; cell = back[cell])
        {
            way.Add(new Vector2(cell.X + 0.5f, cell.Y + 0.5f));
        }

        way.Reverse();
        return way;
    }

    // The doorstep lies just past the front edge and counts as the cell inside it.
    private Vector2I Cell(FloorPlan floor, Vector2 position)
        => new(Math.Clamp((int)position.X, 0, floor.Width - 1), Math.Clamp((int)position.Y, 0, floor.Depth - 1));
}
