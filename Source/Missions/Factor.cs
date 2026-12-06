namespace Markwardt.CultManager;

/// <summary>
/// One thing that raises or lowers a mission's chance.
/// </summary>
/// <param name="Reason">What it is.</param>
/// <param name="Percent">How much it adds.</param>
/// <param name="About">How it comes about, for those who want to know, or nothing.</param>
internal readonly record struct Factor(string Reason, int Percent, string About = "");
