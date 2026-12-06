namespace Markwardt.CultManager;

/// <summary>
/// Converts between grid positions and pixels of the town map, which shows the town the way the world does,
/// as a diamond, but small.
/// </summary>
internal interface IMapProjection
{
    /// <summary>
    /// Gets the size of the map of a town, in pixels.
    /// </summary>
    /// <param name="town">The town.</param>
    /// <returns>The size.</returns>
    Vector2I SizeOf(TownMap town);

    /// <summary>
    /// Gets the map pixel of a grid position, where a whole number is the middle of a cell.
    /// </summary>
    /// <param name="town">The town.</param>
    /// <param name="grid">The grid position.</param>
    /// <returns>The map pixel.</returns>
    Vector2 ToMap(TownMap town, Vector2 grid);

    /// <summary>
    /// Gets the grid position under a map pixel, the inverse of <see cref="ToMap"/>.
    /// </summary>
    /// <param name="town">The town.</param>
    /// <param name="pixel">The map pixel.</param>
    /// <returns>The grid position.</returns>
    Vector2 ToGrid(TownMap town, Vector2 pixel);
}

/// <inheritdoc />
internal sealed class MapProjection : IMapProjection
{
    /// <inheritdoc />
    public Vector2I SizeOf(TownMap town)
        => new(town.Playable.Width + town.Playable.Height, (town.Playable.Width + town.Playable.Height) / 2);

    /// <inheritdoc />
    public Vector2 ToMap(TownMap town, Vector2 grid)
    {
        Vector2 local = grid - new Vector2(town.Playable.X, town.Playable.Y);
        return new(local.X - local.Y + town.Playable.Height, (local.X + local.Y + 1) / 2f);
    }

    /// <inheritdoc />
    public Vector2 ToGrid(TownMap town, Vector2 pixel)
    {
        float difference = pixel.X - town.Playable.Height;
        float sum = (pixel.Y * 2f) - 1f;
        return new Vector2(((sum + difference) / 2f) + town.Playable.X, ((sum - difference) / 2f) + town.Playable.Y);
    }
}
