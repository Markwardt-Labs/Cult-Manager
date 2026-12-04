namespace Markwardt.CultManager;

/// <summary>
/// Converts between grid positions and world pixels for the 2:1 isometric view. Every number of the
/// projection lives here and nowhere else.
/// </summary>
internal interface IIsometricProjection
{
    /// <summary>
    /// Gets the width in pixels of one ground tile.
    /// </summary>
    int TileWidth { get; }

    /// <summary>
    /// Gets the height in pixels of one ground tile.
    /// </summary>
    int TileHeight { get; }

    /// <summary>
    /// Gets the world pixel of a fractional grid position, where a whole number is the middle of a cell.
    /// </summary>
    /// <param name="grid">The grid position.</param>
    /// <returns>The world pixel.</returns>
    Vector2 ToScreen(Vector2 grid);

    /// <summary>
    /// Gets the grid position of a world pixel, the inverse of <see cref="ToScreen"/>.
    /// </summary>
    /// <param name="screen">The world pixel.</param>
    /// <returns>The fractional grid position.</returns>
    Vector2 ToGrid(Vector2 screen);

    /// <summary>
    /// Gets the world pixel of the bottom vertex of a footprint, where its sprite is anchored.
    /// </summary>
    /// <param name="origin">The footprint's cell with the lowest column and row.</param>
    /// <param name="width">The footprint size along X.</param>
    /// <param name="depth">The footprint size along Y.</param>
    /// <returns>The bottom vertex.</returns>
    Vector2 FootprintAnchor(GridCell origin, int width, int depth);
}

/// <inheritdoc />
internal sealed class IsometricProjection : IIsometricProjection
{
    /// <inheritdoc />
    public int TileWidth { get; } = 32;

    /// <inheritdoc />
    public int TileHeight { get; } = 16;

    /// <inheritdoc />
    public Vector2 ToScreen(Vector2 grid)
        => new((grid.X - grid.Y) * TileWidth / 2f, (grid.X + grid.Y) * TileHeight / 2f);

    /// <inheritdoc />
    public Vector2 ToGrid(Vector2 screen)
    {
        float sum = (screen.X / (TileWidth / 2f)) + (screen.Y / (TileHeight / 2f));
        float difference = (screen.Y / (TileHeight / 2f)) - (screen.X / (TileWidth / 2f));
        return new Vector2(sum / 2f, difference / 2f);
    }

    /// <inheritdoc />
    public Vector2 FootprintAnchor(GridCell origin, int width, int depth)
        => ToScreen(new Vector2(origin.X + width - 1, origin.Y + depth - 1)) + new Vector2(0f, TileHeight / 2f);
}
