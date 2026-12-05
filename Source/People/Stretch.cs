namespace Markwardt.CultManager;

/// <summary>
/// Where somebody is in their day.
/// </summary>
/// <param name="Block">What this stretch is given to.</param>
/// <param name="Into">Game minutes since it began.</param>
/// <param name="Left">Game minutes until it ends.</param>
internal readonly record struct Stretch(TimeBlock Block, double Into, double Left);
