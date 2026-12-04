namespace Markwardt.CultManager;

/// <summary>
/// A burst of animation in the world, in the order of the effect sheet.
/// </summary>
internal enum EffectKind
{
    /// <summary>A hex strikes.</summary>
    Hex,

    /// <summary>Dread falls.</summary>
    Dread,

    /// <summary>Whispers swirl.</summary>
    Whisper,

    /// <summary>Wounds close.</summary>
    Mend,

    /// <summary>Something is called up.</summary>
    Summon,

    /// <summary>A blow lands.</summary>
    Hit,

    /// <summary>Smoke.</summary>
    Smoke,
}
