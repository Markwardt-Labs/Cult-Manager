namespace Markwardt.CultManager;

/// <summary>
/// One thing that raises or lowers a mission's chance.
/// </summary>
/// <param name="Reason">What it is.</param>
/// <param name="Percent">How much it adds.</param>
internal readonly record struct Factor(string Reason, int Percent);
