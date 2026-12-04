namespace Markwardt.CultManager;

/// <summary>
/// A column on the move: its walkers, the line they follow and how far its head has got.
/// </summary>
internal sealed class March
{
    /// <summary>Gets the walkers, the leader first.</summary>
    public required List<Person> Column { get; init; }

    /// <summary>Gets the line followed, from where the leader set out to where the column is going.</summary>
    public required List<Vector2> Route { get; init; }

    /// <summary>Gets or sets the cells the leader has covered.</summary>
    public float Covered { get; set; }

    /// <summary>Gets the length of the line, in cells.</summary>
    public float Length => Route.Zip(Route.Skip(1), (from, to) => from.DistanceTo(to)).Sum();
}
