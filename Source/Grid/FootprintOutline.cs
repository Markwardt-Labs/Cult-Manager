namespace Markwardt.CultManager;

/// <summary>
/// Cuts the outline of a footprint into pieces that can each be sorted among what stands on the ground.
/// </summary>
internal interface IFootprintOutline
{
    /// <summary>
    /// Cuts an outline a half tile at a time, matching the strips tall pictures are sorted by.
    /// </summary>
    /// <param name="origin">The footprint's first cell.</param>
    /// <param name="width">Its size in cells along X.</param>
    /// <param name="depth">Its size in cells along Y.</param>
    /// <returns>The two far edges, sorted behind what stands on the footprint, and the two near edges, sorted in front of it.</returns>
    IReadOnlyList<GroundLine> Cut(GridCell origin, int width, int depth);
}

/// <inheritdoc />
internal sealed class FootprintOutline(IIsometricProjection projection) : IFootprintOutline
{
    /// <inheritdoc />
    public IReadOnlyList<GroundLine> Cut(GridCell origin, int width, int depth)
    {
        Vector2 low = new(origin.X - 0.5f, origin.Y - 0.5f);
        Vector2 far = projection.ToScreen(low);
        Vector2 near = projection.ToScreen(low + new Vector2(width, depth));
        float left = projection.ToScreen(low + new Vector2(0, depth)).X;
        int step = projection.TileWidth / 2;
        List<GroundLine> lines = [];
        for (int piece = 0; piece < width + depth; piece++)
        {
            float from = left + (piece * step);
            float to = from + step;
            Vector2 farFrom = new(from, far.Y + (MathF.Abs(from - far.X) / 2f));
            Vector2 farTo = new(to, far.Y + (MathF.Abs(to - far.X) / 2f));
            Vector2 nearFrom = new(from, near.Y - (MathF.Abs(from - near.X) / 2f));
            Vector2 nearTo = new(to, near.Y - (MathF.Abs(to - near.X) / 2f));
            lines.Add(new() { From = farFrom, To = farTo, Depth = MathF.Round((farFrom.Y + farTo.Y) / 2f) });
            // One past the building's own strip, which lies along the same edge and would otherwise hide it.
            lines.Add(new() { From = nearFrom, To = nearTo, Depth = MathF.Round((nearFrom.Y + nearTo.Y) / 2f) + 1 });
        }

        return lines;
    }
}
