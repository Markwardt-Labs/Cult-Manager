namespace Markwardt.CultManager;

/// <summary>
/// One figure of what comes in or goes out, written as a number and an icon. Rates are by the hour, awake, unless nightly.
/// </summary>
internal sealed record RateFigure
{
    /// <summary>Gets what it is a figure of.</summary>
    public required Icon Icon { get; init; }

    /// <summary>Gets how much, negative where it takes.</summary>
    public required double Amount { get; init; }

    /// <summary>Gets a value indicating whether it is settled once, at midnight.</summary>
    public bool Nightly { get; init; }

    /// <summary>Gets whether it is welcome: police attention is better falling, and a find is neither gain nor cost.</summary>
    public Tone Tone => Icon switch
    {
        Icon.Find => Tone.Plain,
        Icon.Heat => Amount > 0 ? Tone.Bad : Tone.Good,
        _ => Amount < 0 ? Tone.Bad : Tone.Good,
    };

    /// <summary>Gets the figure and its icon, after the moon where nightly.</summary>
    public string Text => $"{(Nightly ? $"{Icon.Moon.Glyph} " : string.Empty)}{Amount.ToString("#,0.#", CultureInfo.InvariantCulture)}{Icon.Glyph}";
}
