namespace Markwardt.CultManager;

/// <summary>
/// One ground tile of the town, addressed by column and row.
/// </summary>
/// <param name="X">The column, which runs down and to the right on screen.</param>
/// <param name="Y">The row, which runs down and to the left on screen.</param>
internal readonly record struct GridCell(int X, int Y)
{
    /// <summary>
    /// Gets the cell containing a fractional grid position, where a whole number is the middle of a cell.
    /// </summary>
    /// <param name="grid">The grid position.</param>
    /// <returns>The containing cell.</returns>
    public static GridCell At(Vector2 grid)
        => new((int)MathF.Floor(grid.X + 0.5f), (int)MathF.Floor(grid.Y + 0.5f));

    /// <summary>
    /// Gets the middle of the cell in fractional grid coordinates.
    /// </summary>
    public Vector2 Center => new(X, Y);

    /// <summary>
    /// Gets the cell a number of tiles away.
    /// </summary>
    /// <param name="x">Columns to move.</param>
    /// <param name="y">Rows to move.</param>
    /// <returns>The offset cell.</returns>
    public GridCell Offset(int x, int y)
        => new(X + x, Y + y);
}
