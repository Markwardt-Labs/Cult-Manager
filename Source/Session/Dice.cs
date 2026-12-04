namespace Markwardt.CultManager;

/// <summary>
/// The chance in the game, behind an interface so that tests can decide it.
/// </summary>
internal interface IDice
{
    /// <summary>
    /// Gets a number from 0 up to but not including 1.
    /// </summary>
    /// <returns>The number.</returns>
    double Roll();
}

/// <inheritdoc />
internal sealed class Dice : IDice
{
    private readonly Random random = new();

    /// <inheritdoc />
    public double Roll()
        => random.NextDouble();
}
