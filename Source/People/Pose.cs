namespace Markwardt.CultManager;

/// <summary>
/// The gesture somebody makes while they stand.
/// </summary>
internal enum Pose
{
    /// <summary>Simply stands.</summary>
    None,

    /// <summary>Busy with their hands.</summary>
    Work,

    /// <summary>Talking.</summary>
    Talk,

    /// <summary>Holding something out, or reaching for what is held out.</summary>
    Offer,

    /// <summary>Arms raised.</summary>
    Cheer,

    /// <summary>Kneeling, head bowed.</summary>
    Pray,
}

/// <summary>
/// Shows a gesture.
/// </summary>
internal static class PoseExtensions
{
    extension(Pose pose)
    {
        /// <summary>
        /// Gets the column of the character sheet to show at a moment of the gesture.
        /// </summary>
        /// <param name="time">Real seconds, ever rising.</param>
        /// <param name="person">Who makes it, so that not all move as one.</param>
        /// <param name="partner">Who they are face to face with, or null; the two take turns to speak.</param>
        /// <returns>The column.</returns>
        public int Column(double time, int person, int? partner)
        {
            int beat = Math.Abs((int)(time * 1.6) + person) % 2;
            return pose switch
            {
                Pose.Work => beat == 0 ? 5 : 0,
                Pose.Talk => Math.Abs((int)(time * 0.6) + (person > (partner ?? -1) ? 1 : 0)) % 2 == 0 && (int)(time * 4) % 2 == 0 ? 7 : 0,
                Pose.Offer => 8,
                Pose.Cheer => beat == 0 ? 9 : 0,
                Pose.Pray => 10,
                _ => 0,
            };
        }
    }
}
