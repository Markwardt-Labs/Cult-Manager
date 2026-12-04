namespace Markwardt.CultManager;

/// <summary>
/// One person's part in the arrangement of a mission.
/// </summary>
/// <param name="Place">Where they stand and which way they face.</param>
/// <param name="Pose">The gesture they make there.</param>
/// <param name="Outside">Whether they stay out of doors although the place is a building.</param>
internal readonly record struct Station(Place Place, Pose Pose, bool Outside);
