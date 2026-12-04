namespace Markwardt.CultManager;

/// <summary>
/// Lengths of game time in words.
/// </summary>
internal static class GameSpan
{
    extension(double minutes)
    {
        /// <summary>Gets the length in whole minutes, rounded up, as hours and minutes.</summary>
        public string Spelled
        {
            get
            {
                int whole = (int)Math.Ceiling(Math.Max(0, minutes));
                return whole < 60 ? $"{whole} min" : whole % 60 == 0 ? $"{whole / 60} h" : $"{whole / 60} h {whole % 60} min";
            }
        }
    }
}
