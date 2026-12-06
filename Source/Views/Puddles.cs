namespace Markwardt.CultManager;

/// <summary>
/// Where water would stand on paved ground after rain.
/// </summary>
internal interface IPuddles
{
    /// <summary>
    /// Gets the cells of the town that hold a puddle in the rain. The same town always has the same ones.
    /// </summary>
    /// <param name="town">The town.</param>
    /// <returns>The cells.</returns>
    IReadOnlyList<GridCell> Cells(TownMap town);
}

/// <inheritdoc />
internal sealed class Puddles : IPuddles
{
    private readonly int sparseness = 17;

    /// <inheritdoc />
    public IReadOnlyList<GridCell> Cells(TownMap town)
        => [.. from y in Enumerable.Range(0, town.Height)
               from x in Enumerable.Range(0, town.Width)
               let cell = new GridCell(x, y)
               where town.GroundAt(cell) is Ground.Asphalt or Ground.Sidewalk or Ground.Plaza or Ground.Concrete or Ground.Parking && Hash(x, y) % sparseness == 0
               select cell];

    private uint Hash(int x, int y)
        => (uint)(((x * 73856093) ^ (y * 19349663)) & 0x7fffffff) % 9973u;
}
