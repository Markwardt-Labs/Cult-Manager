namespace Markwardt.CultManager;

/// <summary>
/// Who must be among those carrying out a mission.
/// </summary>
internal enum Leader
{
    /// <summary>Anybody.</summary>
    Anyone,

    /// <summary>The prophet, an Acolyte or a High Priest.</summary>
    Trusted,

    /// <summary>The prophet himself.</summary>
    Prophet,
}
