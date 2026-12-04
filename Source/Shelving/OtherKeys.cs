namespace Markwardt.CultManager;

/// <summary>
/// The names sounds, shaders and fonts are registered under.
/// </summary>
internal static class OtherKeys
{
    internal const string Windows = nameof(Windows);
    internal const string Music = nameof(Music);

    /// <summary>
    /// The sound of rain.
    /// </summary>
    internal const string Rain = nameof(Rain);
    internal const string HeadingFont = nameof(HeadingFont);
    internal const string BodyFont = nameof(BodyFont);

    /// <summary>
    /// Gets the name of a cue's sound.
    /// </summary>
    /// <param name="cue">The cue.</param>
    /// <returns>The key.</returns>
    internal static string Sound(Cue cue)
        => $"Cue.{cue}";
}
