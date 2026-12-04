namespace Markwardt.CultManager;

/// <summary>
/// Where somebody means to be and what for.
/// </summary>
/// <param name="Site">The place.</param>
/// <param name="Activity">What they do there.</param>
internal readonly record struct ScheduleStep(int Site, Activity Activity);
