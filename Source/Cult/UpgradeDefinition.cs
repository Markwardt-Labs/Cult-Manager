namespace Markwardt.CultManager;

/// <summary>
/// The fixed facts of one room or fitting.
/// </summary>
internal sealed record UpgradeDefinition
{
    /// <summary>Gets which it is.</summary>
    public required Upgrade Upgrade { get; init; }

    /// <summary>Gets the name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what it does.</summary>
    public required string Effect { get; init; }

    /// <summary>Gets the funds it costs.</summary>
    public required int Funds { get; init; }

    /// <summary>Gets the supplies it costs.</summary>
    public required int Supplies { get; init; }

    /// <summary>Gets the reputation level from which it can be built.</summary>
    public required int ReputationLevel { get; init; }
}
