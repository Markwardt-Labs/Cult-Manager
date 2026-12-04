namespace Markwardt.CultManager;

/// <summary>
/// Whether the game makes noise.
/// </summary>
internal interface ISoundSettings
{
    /// <summary>
    /// Gets or sets whether everything is silent.
    /// </summary>
    bool Muted { get; set; }
}

/// <inheritdoc />
internal sealed class SoundSettings : ISoundSettings
{
    /// <inheritdoc />
    public bool Muted { get; set; }
}
