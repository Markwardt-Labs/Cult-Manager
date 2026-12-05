namespace Markwardt.CultManager;

/// <summary>
/// One rung of the prophet's homes, from a park bench to a temple.
/// </summary>
internal sealed record SanctumLevel
{
    /// <summary>Gets the rung, from 0.</summary>
    public required int Level { get; init; }

    /// <summary>Gets its name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets how it is spoken of in a sentence.</summary>
    public required string Phrase { get; init; }

    /// <summary>Gets how many followers it holds.</summary>
    public required int Capacity { get; init; }

    /// <summary>Gets the money to move in.</summary>
    public int Money { get; init; }

    /// <summary>Gets the supplies to move in.</summary>
    public int Supplies { get; init; }

    /// <summary>Gets the reputation level from which it can be had.</summary>
    public required int ReputationLevel { get; init; }

    /// <summary>Gets the money it costs each day.</summary>
    public required int Upkeep { get; init; }
}
