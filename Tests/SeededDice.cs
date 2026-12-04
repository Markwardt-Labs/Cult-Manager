namespace Markwardt.CultManager;

/// <summary>
/// Dice that roll the same every run.
/// </summary>
/// <param name="seed">The seed.</param>
internal sealed class SeededDice(int seed) : IDice
{
    private readonly Random random = new(seed);

    /// <inheritdoc />
    public double Roll()
        => random.NextDouble();
}
