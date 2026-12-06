namespace Markwardt.CultManager;

/// <summary>
/// A rectangle of cells.
/// </summary>
/// <param name="X">The lowest column.</param>
/// <param name="Y">The lowest row.</param>
/// <param name="Width">The columns it covers.</param>
/// <param name="Height">The rows it covers.</param>
internal readonly record struct GridRegion(int X, int Y, int Width, int Height)
{
    /// <summary>Gets the middle of the rectangle, in fractional cells.</summary>
    public Vector2 Center => new(X + ((Width - 1) / 2f), Y + ((Height - 1) / 2f));

    /// <summary>
    /// Tells whether a cell lies inside.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Whether it does.</returns>
    public bool Contains(GridCell cell)
        => cell.X >= X && cell.Y >= Y && cell.X < X + Width && cell.Y < Y + Height;

    /// <summary>
    /// Pulls a point into the rectangle.
    /// </summary>
    /// <param name="point">The point, in fractional cells.</param>
    /// <returns>The nearest point inside.</returns>
    public Vector2 Clamp(Vector2 point)
        => point.Clamp(new Vector2(X, Y), new Vector2(X + Width - 1, Y + Height - 1));
}
