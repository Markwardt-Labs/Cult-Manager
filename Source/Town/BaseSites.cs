namespace Markwardt.CultManager;

/// <summary>
/// Where the prophet lives at each rung.
/// </summary>
internal static class BaseSites
{
    extension(TownMap town)
    {
        /// <summary>
        /// Gets the place the cult calls home.
        /// </summary>
        /// <param name="level">The rung of the prophet's homes.</param>
        /// <returns>The park, the motel, the apartments or, from the shack on, the cult's own lot.</returns>
        public Site Base(int level)
            => town.First(level switch
            {
                0 => SiteKind.Park,
                1 => SiteKind.Motel,
                2 => SiteKind.Apartments,
                _ => SiteKind.Headquarters,
            });
    }
}
