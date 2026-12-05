namespace Markwardt.CultManager;

/// <summary>
/// How the faithful are listed.
/// </summary>
internal enum FlockOrder
{
    /// <summary>The wavering first, then by rank.</summary>
    Standing,

    /// <summary>The least loyal first.</summary>
    Loyalty,

    /// <summary>The most charming first.</summary>
    Charm,

    /// <summary>The stealthiest first.</summary>
    Stealth,

    /// <summary>The strongest first.</summary>
    Muscle,

    /// <summary>The deepest in the occult first.</summary>
    Occult,
}
