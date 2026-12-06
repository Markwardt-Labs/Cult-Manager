namespace Markwardt.CultManager;

/// <summary>
/// A building that only stands for looks, past the edge of play.
/// </summary>
/// <param name="Type">What it is.</param>
/// <param name="Origin">Its lowest cell.</param>
/// <param name="Look">Which of its kind's pictures it wears.</param>
internal sealed record Backdrop(SiteType Type, GridCell Origin, int Look);
