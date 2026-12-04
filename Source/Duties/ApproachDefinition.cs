namespace Markwardt.CultManager;

/// <summary>
/// One way of winning somebody's trust.
/// </summary>
internal sealed record ApproachDefinition
{
    /// <summary>Gets which way it is.</summary>
    public required Approach Approach { get; init; }

    /// <summary>Gets the name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what it amounts to.</summary>
    public required string Description { get; init; }

    /// <summary>Gets the stage at which it is learned.</summary>
    public required int Stage { get; init; }

    /// <summary>Gets the dollars it uses up in an hour.</summary>
    public double Price { get; init; }

    /// <summary>Gets the trust it wins in an hour, before the person is taken into account.</summary>
    public required double Strength { get; init; }

    /// <summary>Gets who is able to take it.</summary>
    public Leader Leader { get; init; }
}
