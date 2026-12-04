namespace Markwardt.CultManager;

/// <summary>
/// Common throws of the dice.
/// </summary>
internal static class DiceExtensions
{
    extension(IDice dice)
    {
        /// <summary>
        /// Tells whether something of a given likelihood happens.
        /// </summary>
        /// <param name="probability">The likelihood, 0 to 1.</param>
        /// <returns>Whether it happens.</returns>
        public bool Chance(double probability)
            => dice.Roll() < probability;

        /// <summary>
        /// Gets a whole number between two bounds.
        /// </summary>
        /// <param name="minimum">The lowest it can be.</param>
        /// <param name="maximum">The highest it can be.</param>
        /// <returns>The number.</returns>
        public int Range(int minimum, int maximum)
            => minimum + (int)(dice.Roll() * (maximum - minimum + 1));
    }
}
