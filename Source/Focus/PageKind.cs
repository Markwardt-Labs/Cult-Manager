namespace Markwardt.CultManager;

/// <summary>
/// What the side panel shows.
/// </summary>
internal enum PageKind
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>The missions known.</summary>
    Missions,

    /// <summary>One mission being planned.</summary>
    Plan,

    /// <summary>The followers.</summary>
    Flock,

    /// <summary>What everybody is kept at.</summary>
    Duties,

    /// <summary>The headquarters.</summary>
    Sanctum,

    /// <summary>Businesses, law and propaganda.</summary>
    Town,

    /// <summary>The dark arts.</summary>
    Spells,

    /// <summary>One person.</summary>
    Person,

    /// <summary>One place.</summary>
    Site,

    /// <summary>The people being won over.</summary>
    Prospects,

    /// <summary>What comes in and goes out each day.</summary>
    Supply,

    /// <summary>The world map.</summary>
    World,

    /// <summary>The city's districts and the war for them.</summary>
    City,

    /// <summary>The shortcuts of cheat mode.</summary>
    Cheats,
}
