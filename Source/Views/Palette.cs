namespace Markwardt.CultManager;

/// <summary>
/// The colors of the interface.
/// </summary>
internal static class Palette
{
    /// <summary>Gets the color of panel backgrounds.</summary>
    public static Color Panel { get; } = new(0.075f, 0.05f, 0.095f, 0.94f);

    /// <summary>Gets the color of cards inside panels.</summary>
    public static Color Card { get; } = new(0.14f, 0.095f, 0.16f, 0.96f);

    /// <summary>Gets the color of resting buttons.</summary>
    public static Color Button { get; } = new(0.27f, 0.08f, 0.13f);

    /// <summary>Gets the color of hovered buttons.</summary>
    public static Color Hover { get; } = new(0.43f, 0.11f, 0.17f);

    /// <summary>Gets the color of trim.</summary>
    public static Color Gold { get; } = new(0.78f, 0.62f, 0.33f);

    /// <summary>Gets the color of ordinary text.</summary>
    public static Color Bone { get; } = new(0.91f, 0.87f, 0.78f);

    /// <summary>Gets the color of faint text.</summary>
    public static Color Faint { get; } = new(0.62f, 0.56f, 0.62f);

    /// <summary>Gets the color of good news.</summary>
    public static Color Good { get; } = new(0.6f, 0.82f, 0.45f);

    /// <summary>Gets the color of bad news.</summary>
    public static Color Bad { get; } = new(0.92f, 0.42f, 0.36f);

    /// <summary>Gets the color of omens.</summary>
    public static Color Omen { get; } = new(0.74f, 0.56f, 0.95f);

    /// <summary>
    /// Gets the color of news of a tone.
    /// </summary>
    /// <param name="tone">The tone.</param>
    /// <returns>The color.</returns>
    public static Color Of(Tone tone)
        => tone switch
        {
            Tone.Good => Good,
            Tone.Bad => Bad,
            Tone.Omen => Omen,
            _ => Bone,
        };
}
