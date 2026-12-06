namespace Markwardt.CultManager;

/// <summary>
/// A straight road across the whole town, with a sidewalk on each side. The paint on it and the traffic
/// along it both follow the lanes it gives.
/// </summary>
/// <param name="AlongX">Whether it runs along X; otherwise along Y.</param>
/// <param name="Start">The first row (or column) of its near sidewalk.</param>
/// <param name="Asphalt">The number of asphalt rows (or columns).</param>
/// <param name="Walk">The width of each sidewalk.</param>
internal readonly record struct Street(bool AlongX, int Start, int Asphalt, int Walk = 2)
{
    /// <summary>Gets the total width including both sidewalks.</summary>
    public int Width => Asphalt + (2 * Walk);

    /// <summary>Gets the first asphalt row or column.</summary>
    public int Road => Start + Walk;

    /// <summary>Gets the row or column one past the far sidewalk.</summary>
    public int End => Start + Width;

    /// <summary>Gets the number of lanes each way: one on a lesser street, two on an avenue and three on a city boulevard.</summary>
    public int LanesEachWay => Asphalt >= 12 ? 3 : Asphalt >= 8 ? 2 : 1;

    /// <summary>Gets the width of one lane, in cells.</summary>
    public int LaneWidth => Asphalt / (2 * LanesEachWay);

    /// <summary>
    /// Tells whether the center line runs along the far edge of an asphalt row.
    /// </summary>
    /// <param name="row">The row, counted from the first asphalt row.</param>
    /// <returns>Whether it does.</returns>
    public bool HasCenterLine(int row)
        => row + 1 == Asphalt / 2;

    /// <summary>
    /// Tells whether a line between two lanes going the same way runs along the far edge of an asphalt row.
    /// </summary>
    /// <param name="row">The row, counted from the first asphalt row.</param>
    /// <returns>Whether it does.</returns>
    public bool HasLaneLine(int row)
        => (row + 1) % LaneWidth == 0 && row + 1 < Asphalt && !HasCenterLine(row);

    /// <summary>
    /// Gets the middle of a lane across the street, where traffic keeps to the right.
    /// </summary>
    /// <param name="direction">+1 or -1 along the street.</param>
    /// <param name="lane">The lane, counted from 0 beside the center line out to the curb.</param>
    /// <returns>The fractional row (or column).</returns>
    public float LaneMiddle(int direction, int lane)
    {
        // Heading +X keeps to the +Y half, heading +Y to the -X half.
        int side = AlongX == direction > 0 ? 1 : -1;
        return Road - 0.5f + (Asphalt / 2f) + (side * (lane + 0.5f) * LaneWidth);
    }
}
