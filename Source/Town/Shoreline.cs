namespace Markwardt.CultManager;

/// <summary>
/// Where water meets land. The town marks water cell by cell; this draws one smooth, slightly irregular edge
/// round those cells for whatever pictures them.
/// </summary>
internal interface IShoreline
{
    /// <summary>
    /// Tells how far inside the water's edge a point is.
    /// </summary>
    /// <param name="town">The town.</param>
    /// <param name="point">The grid position, where a whole number is the middle of a cell.</param>
    /// <returns>The distance in cells, roughly, positive in the water and negative on land.</returns>
    float Depth(TownMap town, Vector2 point);
}

/// <inheritdoc />
internal sealed class Shoreline : IShoreline
{
    // How far round a point the water cells are counted: the further, the rounder the corners. Water much
    // narrower than this would not show at all.
    private readonly float reach = 2.4f;

    // Over half, so that the edge keeps inside the water cells and nobody walking beside them stands in it.
    private readonly float level = 0.57f;

    // How fast the share of water round a point changes per cell across a straight edge, to tell it as a distance.
    private readonly float slope = 0.38f;

    /// <inheritdoc />
    public float Depth(TownMap town, Vector2 point)
    {
        float wet = 0;
        for (int y = Mathf.FloorToInt(point.Y - reach); y <= Mathf.CeilToInt(point.Y + reach); y++)
        {
            for (int x = Mathf.FloorToInt(point.X - reach); x <= Mathf.CeilToInt(point.X + reach); x++)
            {
                GridCell cell = new(x, y);
                if (town.Has(cell) && town.GroundAt(cell) == Ground.Water)
                {
                    wet += Share(point.X - x + 0.5f) * Share(point.Y - y + 0.5f);
                }
            }
        }

        // Dry land far from any water stays plainly dry, whatever the wobble.
        return wet == 0 ? -reach : (wet + Wobble(point) - level) / slope;
    }

    // The part of the weight round a point that falls on one cell along one axis, the point being so far past the
    // cell's near side.
    private float Share(float past)
        => Below(past) - Below(past - 1f);

    // A weight shaped as a tent about the point, summed up to an offset from it.
    private float Below(float offset)
    {
        float at = Math.Clamp(offset / reach, -1f, 1f);
        return at < 0 ? (at + 1f) * (at + 1f) / 2f : 1f - ((1f - at) * (1f - at) / 2f);
    }

    // Broad bays and points, with a finer raggedness on them.
    private float Wobble(Vector2 point)
        => ((Noise(point / 2.1f) - 0.5f) * 0.3f) + ((Noise((point / 0.75f) + new Vector2(17.3f, 5.1f)) - 0.5f) * 0.08f);

    private float Noise(Vector2 at)
    {
        int x = Mathf.FloorToInt(at.X);
        int y = Mathf.FloorToInt(at.Y);
        float across = Mathf.SmoothStep(0f, 1f, at.X - x);
        float down = Mathf.SmoothStep(0f, 1f, at.Y - y);
        return Mathf.Lerp(Mathf.Lerp(Corner(x, y), Corner(x + 1, y), across), Mathf.Lerp(Corner(x, y + 1), Corner(x + 1, y + 1), across), down);
    }

    // A fixed value from zero to one for each point of the lattice, the same in every game.
    private float Corner(int x, int y)
    {
        uint hash = ((uint)x * 374761393u) ^ ((uint)y * 668265263u);
        hash = (hash ^ (hash >> 13)) * 1274126177u;
        return (hash >> 8 & 1023u) / 1023f;
    }
}
