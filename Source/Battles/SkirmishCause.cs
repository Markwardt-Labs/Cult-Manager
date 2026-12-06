namespace Markwardt.CultManager;

/// <summary>
/// Who the faithful are fighting, and why.
/// </summary>
internal enum SkirmishCause
{
    /// <summary>The law, in a raid or a mission against it.</summary>
    Police,

    /// <summary>A rival cult in its district of the city.</summary>
    Turf,

    /// <summary>A rival cult's host on the road to its home town.</summary>
    Assault,

    /// <summary>A rival cult's raid on the valley.</summary>
    Defence,

    /// <summary>The knights of the secret order.</summary>
    Purge,
}
