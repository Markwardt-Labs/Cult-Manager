namespace Markwardt.CultManager;

/// <summary>
/// Whatever sky a test wants.
/// </summary>
internal sealed class FakeWeather : IWeather
{
    /// <inheritdoc />
    public Sky Now { get; set; }

    /// <inheritdoc />
    public double Changes => 0;

    /// <inheritdoc />
    public Sky At(double minutes)
        => Now;
}
