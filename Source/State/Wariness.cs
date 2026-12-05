namespace Markwardt.CultManager;

/// <summary>
/// How readily the town grows suspicious, chosen when the cult is founded. It is how hard the game is.
/// </summary>
internal enum Wariness
{
    /// <summary>Slow to suspect and quick to confide.</summary>
    Sleepy,

    /// <summary>The town as it usually is.</summary>
    Ordinary,

    /// <summary>Quick to suspect and slow to confide.</summary>
    Watchful,
}

/// <summary>
/// What each wariness changes.
/// </summary>
internal static class WarinessExtensions
{
    extension(Wariness wariness)
    {
        /// <summary>
        /// Gets what police attention drawn is multiplied by.
        /// </summary>
        public double Notice => wariness switch
        {
            Wariness.Sleepy => 0.6,
            Wariness.Watchful => 1.4,
            _ => 1
        };

        /// <summary>
        /// Gets what trust and brainwashing won are multiplied by.
        /// </summary>
        public double Trusting => wariness switch
        {
            Wariness.Sleepy => 1.25,
            Wariness.Watchful => 0.85,
            _ => 1
        };

        /// <summary>
        /// Gets what choosing it means, as told to the player.
        /// </summary>
        public string Meaning => wariness switch
        {
            Wariness.Sleepy => "Easier. People warm to you a quarter faster, and the police notice much less.",
            Wariness.Watchful => "Harder. People are slower to trust you, and the police notice much more.",
            _ => "The game as it is meant to be played."
        };
    }
}
