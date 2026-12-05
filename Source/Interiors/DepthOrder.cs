namespace Markwardt.CultManager;

/// <summary>
/// Orders what stands on a floor from the back to the front. One point per picture to sort by is not enough: a
/// wall beside the far end of a bed has its middle nearer than the bed's, yet the bed is in front of it.
/// </summary>
internal interface IDepthOrder
{
    /// <summary>
    /// Orders pictures for drawing.
    /// </summary>
    /// <param name="footings">Where each one stands.</param>
    /// <returns>Their indices, the one to draw first before the rest.</returns>
    IReadOnlyList<int> Arrange(IReadOnlyList<Footing> footings);
}

/// <inheritdoc />
internal sealed class DepthOrder : IDepthOrder
{
    /// <inheritdoc />
    public IReadOnlyList<int> Arrange(IReadOnlyList<Footing> footings)
    {
        List<int>[] later = [.. footings.Select(_ => new List<int>())];
        int[] waiting = new int[footings.Count];
        // Only what shares a stretch of the screen from left to right can hide one another, which is few of a large floor.
        (float Left, int Index)[] across = [.. footings.Select((footing, index) => (Across(footing.Ground).Left - footing.Girth, index)).Order()];
        for (int first = 0; first < across.Length; first++)
        {
            int i = across[first].Index;
            float right = Across(footings[i].Ground).Right + footings[i].Girth;
            for (int second = first + 1; second < across.Length && across[second].Left < right; second++)
            {
                int j = across[second].Index;
                int side = Compare(footings[i], footings[j]);
                if (side != 0)
                {
                    (int back, int front) = side < 0 ? (i, j) : (j, i);
                    later[back].Add(front);
                    waiting[front]++;
                }
            }
        }

        // Where nothing says which goes first, the one reaching farther back does.
        SortedSet<(float Reach, int Index)> ready = new(Enumerable.Range(0, footings.Count).Where(i => waiting[i] == 0).Select(Key));
        SortedSet<(float Reach, int Index)> left = new(Enumerable.Range(0, footings.Count).Select(Key));
        List<int> order = new(footings.Count);
        while (left.Count > 0)
        {
            // Pictures can in rare cases each want to be over the next all the way round; one then has to give.
            (float Reach, int Index) next = ready.Count > 0 ? ready.Min : left.Min;
            ready.Remove(next);
            left.Remove(next);
            order.Add(next.Index);
            waiting[next.Index] = -1;
            foreach (int front in later[next.Index])
            {
                if (--waiting[front] == 0)
                {
                    ready.Add(Key(front));
                }
            }
        }

        return order;

        (float Reach, int Index) Key(int i)
            => (footings[i].Ground.Position.X + footings[i].Ground.Position.Y, i);
    }

    // Below zero if the first is behind the second, above zero if before it, and zero if they never overlap.
    private int Compare(Footing first, Footing second)
    {
        (float firstLeft, float firstRight) = Across(first.Ground);
        (float secondLeft, float secondRight) = Across(second.Ground);
        float left = Math.Max(firstLeft - first.Girth, secondLeft - second.Girth);
        float right = Math.Min(firstRight + first.Girth, secondRight + second.Girth);
        if (right - left <= 0.01f)
        {
            return 0;
        }

        if (On(second.Ground, first.Ground))
        {
            return -1;
        }

        if (On(first.Ground, second.Ground))
        {
            return 1;
        }

        float column = (left + right) / 2;
        return Depth(first.Ground, Math.Clamp(column, firstLeft, firstRight))
            .CompareTo(Depth(second.Ground, Math.Clamp(column, secondLeft, secondRight)));
    }

    private (float Left, float Right) Across(Rect2 ground)
        => (ground.Position.X - ground.End.Y, ground.End.X - ground.Position.Y);

    // Somebody on a chair or a bed is drawn over it.
    private bool On(Rect2 upper, Rect2 lower)
        => upper.Size == Vector2.Zero && lower.HasPoint(upper.Position);

    // How near the viewer the middle of the ground is, along one column of the screen.
    private float Depth(Rect2 ground, float column)
        => Math.Max(ground.Position.X, ground.Position.Y + column) + Math.Min(ground.End.X, ground.End.Y + column) - column;
}
