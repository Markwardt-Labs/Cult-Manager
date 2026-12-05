namespace Markwardt.CultManager;

/// <summary>
/// One thing a stage asks for.
/// </summary>
/// <param name="Text">What the player is told.</param>
/// <param name="Target">The amount needed.</param>
/// <param name="Value">Reads the amount reached.</param>
internal sealed record Objective(string Text, int Target, Func<GameState, int> Value)
{
    /// <summary>Gets the sign that follows each amount, such as that of a percentage.</summary>
    public string Unit { get; init; } = string.Empty;

    /// <summary>Gets where it is worked on, or null when there is nowhere in particular to go.</summary>
    public Lead? Lead { get; init; }

    /// <summary>
    /// Tells whether the objective is met.
    /// </summary>
    /// <param name="state">The game.</param>
    /// <returns>Whether it is met.</returns>
    public bool Met(GameState state)
        => Value(state) >= Target;
}
