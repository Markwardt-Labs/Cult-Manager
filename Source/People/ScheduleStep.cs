namespace Markwardt.CultManager;

/// <summary>
/// Where somebody means to be and what for.
/// </summary>
/// <param name="Site">The place.</param>
/// <param name="Activity">What they do there.</param>
/// <param name="Outside">Whether it is done out of doors in front of the place, though it is a building.</param>
internal readonly record struct ScheduleStep(int Site, Activity Activity, bool Outside = false);
