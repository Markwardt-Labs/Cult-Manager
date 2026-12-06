namespace Markwardt.CultManager;

/// <summary>
/// The icons, in the order of the icon sheet.
/// </summary>
internal enum Icon
{
    /// <summary>Funds.</summary>
    Funds,

    /// <summary>Followers.</summary>
    Followers,

    /// <summary>Supplies.</summary>
    Supplies,

    /// <summary>Pamphlets.</summary>
    Pamphlets,

    /// <summary>Essence.</summary>
    Essence,

    /// <summary>Police attention.</summary>
    Heat,

    /// <summary>Town support.</summary>
    Support,

    /// <summary>Relic.</summary>
    Relic,

    /// <summary>Daytime.</summary>
    Sun,

    /// <summary>Night.</summary>
    Moon,

    /// <summary>Pause.</summary>
    Pause,

    /// <summary>Normal speed.</summary>
    Play,

    /// <summary>Fast.</summary>
    Fast,

    /// <summary>Fastest.</summary>
    Fastest,

    /// <summary>Missions.</summary>
    Missions,

    /// <summary>The flock.</summary>
    Flock,

    /// <summary>The sanctum.</summary>
    Sanctum,

    /// <summary>The town.</summary>
    Town,

    /// <summary>Spells.</summary>
    Spells,

    /// <summary>Help.</summary>
    Help,

    /// <summary>Menu.</summary>
    Menu,

    /// <summary>Whisper.</summary>
    Whisper,

    /// <summary>Veil.</summary>
    Veil,

    /// <summary>Hex.</summary>
    Hex,

    /// <summary>Dread.</summary>
    Dread,

    /// <summary>Mend.</summary>
    Mend,

    /// <summary>Shade.</summary>
    Shade,

    /// <summary>Charm.</summary>
    Charm,

    /// <summary>Stealth.</summary>
    Stealth,

    /// <summary>Muscle.</summary>
    Muscle,

    /// <summary>Occult.</summary>
    Occult,

    /// <summary>Business.</summary>
    Business,

    /// <summary>Police.</summary>
    Police,

    /// <summary>Jail.</summary>
    Jail,

    /// <summary>Warning.</summary>
    Warning,

    /// <summary>Done.</summary>
    Check,

    /// <summary>Locked.</summary>
    Lock,

    /// <summary>The cult's sigil.</summary>
    Sigil,

    /// <summary>The prophet.</summary>
    Prophet,

    /// <summary>The town map.</summary>
    Map,

    /// <summary>Rain.</summary>
    Rain,

    /// <summary>Fog.</summary>
    Fog,

    /// <summary>Duties.</summary>
    Duties,

    /// <summary>Somebody found out about.</summary>
    Find,

    /// <summary>Kindle.</summary>
    Kindle,

    /// <summary>Bounty.</summary>
    Bounty,
}

/// <summary>
/// Writes an icon within a line of text.
/// </summary>
internal static class IconExtensions
{
    extension(Icon icon)
    {
        /// <summary>
        /// Gets the character the icon font draws as this icon, set close after a figure so the two are never parted.
        /// </summary>
        public string Glyph => char.ConvertFromUtf32(0xE000 + (int)icon);

        /// <summary>
        /// Gets what a resource's icon stands for, said where somebody points at it.
        /// </summary>
        public string Named => icon switch
        {
            Icon.Essence => "Dark essence",
            Icon.Heat => "Police attention",
            Icon.Support => "Town support",
            Icon.Find => "People found out about",
            _ => $"{icon}",
        };
    }
}
