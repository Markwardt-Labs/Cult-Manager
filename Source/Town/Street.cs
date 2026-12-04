namespace Markwardt.CultManager;

/// <summary>
/// A straight road across the whole town, with a sidewalk on each side.
/// </summary>
/// <param name="AlongX">Whether it runs along X; otherwise along Y.</param>
/// <param name="Start">The first row (or column) of its near sidewalk.</param>
/// <param name="Lanes">The number of asphalt rows (or columns).</param>
internal readonly record struct Street(bool AlongX, int Start, int Lanes)
{
    /// <summary>Gets the total width including both sidewalks.</summary>
    public int Width => Lanes + 4;

    /// <summary>Gets the first asphalt row or column.</summary>
    public int Road => Start + 2;

    /// <summary>Gets the row or column one past the far sidewalk.</summary>
    public int End => Start + Width;
}
