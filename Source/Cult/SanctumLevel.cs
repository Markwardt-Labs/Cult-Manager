namespace Markwardt.CultManager;

/// <summary>
/// One size of the cult's headquarters.
/// </summary>
internal sealed record SanctumLevel
{
    /// <summary>Gets the level, 1 to 4.</summary>
    public required int Level { get; init; }

    /// <summary>Gets the name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets how many followers it holds.</summary>
    public required int Capacity { get; init; }

    /// <summary>Gets the money to move up to it.</summary>
    public int Money { get; init; }

    /// <summary>Gets the supplies to move up to it.</summary>
    public int Supplies { get; init; }

    /// <summary>Gets the stage from which it can be built.</summary>
    public required int Stage { get; init; }

    /// <summary>Gets the daily running cost.</summary>
    public required int Upkeep { get; init; }
}
