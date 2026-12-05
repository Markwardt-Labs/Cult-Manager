namespace Markwardt.CultManager;

/// <summary>
/// The fixed facts of one spell.
/// </summary>
internal sealed record SpellDefinition
{
    /// <summary>Gets which it is.</summary>
    public required SpellKind Kind { get; init; }

    /// <summary>Gets the name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what it does.</summary>
    public required string Effect { get; init; }

    /// <summary>Gets the depth of dark magic that teaches it.</summary>
    public required int Level { get; init; }

    /// <summary>Gets the essence it costs.</summary>
    public required int Cost { get; init; }

    /// <summary>Gets the game minutes before it can be cast again.</summary>
    public required double Cooldown { get; init; }

    /// <summary>Gets whether it only works in a fight.</summary>
    public bool CombatOnly { get; init; }

    /// <summary>Gets whether, outside a fight, it must be aimed at a spot in the world.</summary>
    public bool Aimed { get; init; }

    /// <summary>Gets how far from the spot aimed at it reaches, in cells.</summary>
    public float Reach { get; init; }
}
