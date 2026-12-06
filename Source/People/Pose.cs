namespace Markwardt.CultManager;

/// <summary>
/// What somebody is seen doing while they stay put.
/// </summary>
internal enum Pose
{
    /// <summary>Simply stands or sits.</summary>
    None,

    /// <summary>Busy with their hands at something before them.</summary>
    Work,

    /// <summary>Talking, taking turns with whoever they talk to.</summary>
    Talk,

    /// <summary>Holding something out, or reaching for what is held out.</summary>
    Offer,

    /// <summary>Arms raised.</summary>
    Cheer,

    /// <summary>Kneeling, or sitting with head bowed.</summary>
    Pray,

    /// <summary>Reading, turning a page now and then.</summary>
    Read,

    /// <summary>Eating.</summary>
    Eat,

    /// <summary>Drinking.</summary>
    Drink,

    /// <summary>Looking at a phone.</summary>
    Phone,

    /// <summary>Looking along a shelf and taking things down.</summary>
    Browse,

    /// <summary>Bent over, going through what lies on the ground.</summary>
    Search,

    /// <summary>Swinging a hammer.</summary>
    Hammer,

    /// <summary>Sweeping.</summary>
    Sweep,

    /// <summary>Dancing.</summary>
    Dance,

    /// <summary>Typing at a desk.</summary>
    Type,

    /// <summary>Asleep on the ground.</summary>
    Sleep,
}

/// <summary>
/// Picks the columns of the character sheet. The order of the columns must match the generator of the sheet.
/// </summary>
internal static class PoseExtensions
{
    extension(Pose pose)
    {
        /// <summary>
        /// Gets how many columns the character sheet has.
        /// </summary>
        public static int Columns => 52;

        /// <summary>
        /// Gets the column of a step.
        /// </summary>
        /// <param name="walked">Cells walked, ever rising.</param>
        /// <param name="stride">Steps to a cell.</param>
        /// <returns>The column.</returns>
        public static int Walking(float walked, float stride)
            => 1 + ((int)(walked * stride) % 4);

        /// <summary>
        /// Gets the column of somebody lying down, breathing slowly.
        /// </summary>
        /// <param name="time">Real seconds, ever rising.</param>
        /// <param name="person">Who.</param>
        /// <returns>The column.</returns>
        public static int Lying(double time, int person)
            => 6 + (Math.Abs((int)(time * 0.6) + person) % 2);

        /// <summary>
        /// Gets the column of a fighter's blow: drawn back, then landed.
        /// </summary>
        /// <param name="landed">Whether the blow has landed.</param>
        /// <returns>The column.</returns>
        public static int Striking(bool landed)
            => landed ? 37 : 36;

        /// <summary>
        /// Gets the column of the character sheet to show at a moment of the pose.
        /// </summary>
        /// <param name="time">Real seconds, ever rising.</param>
        /// <param name="person">Who makes it, so that not all move as one.</param>
        /// <param name="partner">Who they are face to face with, or null; the two take turns to speak.</param>
        /// <param name="seated">Whether they are sitting.</param>
        /// <returns>The column.</returns>
        public int Column(double time, int person, int? partner = null, bool seated = false)
        {
            if (pose == Pose.Sleep)
            {
                return Pose.Lying(time, person);
            }

            if (pose == Pose.Talk && Math.Abs((int)(time * 0.6) + (person > (partner ?? -1) ? 1 : 0)) % 2 != 0)
            {
                // Listening.
                return Pose.None.Column(time, person, null, seated);
            }

            // The first column of the pair, how often it changes, and one beat in how many shows the second.
            (int first, double rate, int every) = seated ? Sat(pose) : Stood(pose);
            bool second = Math.Abs((int)(time * rate) + person) % every == every - 1;
            // At rest while standing, the second look is one apart from the first.
            return second ? (first == 0 ? 5 : first + 1) : first;

            static (int First, double Rate, int Every) Stood(Pose pose)
                => pose switch
                {
                    Pose.Work or Pose.Type => (8, 2.4, 2),
                    Pose.Talk => (10, 4, 2),
                    Pose.Offer => (12, 0.8, 2),
                    Pose.Cheer => (14, 1.6, 2),
                    Pose.Pray => (16, 0.5, 2),
                    Pose.Read => (18, 0.8, 5),
                    Pose.Eat => (20, 1.4, 2),
                    Pose.Drink => (22, 0.9, 3),
                    Pose.Phone => (24, 1.5, 3),
                    Pose.Browse => (26, 0.7, 2),
                    Pose.Search => (28, 1.6, 2),
                    Pose.Hammer => (30, 2.4, 2),
                    Pose.Sweep => (32, 1.8, 2),
                    Pose.Dance => (34, 2.6, 2),
                    _ => (0, 0.8, 4),
                };

            static (int First, double Rate, int Every) Sat(Pose pose)
                => pose switch
                {
                    Pose.Talk or Pose.Offer or Pose.Cheer => (40, 4, 2),
                    Pose.Eat => (42, 1.4, 2),
                    Pose.Drink => (44, 0.9, 3),
                    Pose.Read or Pose.Phone => (46, 0.8, 5),
                    Pose.Work or Pose.Type or Pose.Browse or Pose.Search or Pose.Hammer or Pose.Sweep => (48, 5, 2),
                    Pose.Pray => (50, 0.5, 2),
                    _ => (38, 0.8, 4),
                };
        }
    }
}
