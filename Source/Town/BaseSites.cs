namespace Markwardt.CultManager;

/// <summary>
/// Where the prophet lives at each rung.
/// </summary>
internal static class BaseSites
{
    private static readonly SiteKind[] roosts = [SiteKind.Warehouse, SiteKind.Factory, SiteKind.Laundromat, SiteKind.GasStation, SiteKind.PawnShop, SiteKind.Bar, SiteKind.Diner, SiteKind.Hardware, SiteKind.AutoShop];

    extension(TownMap town)
    {
        /// <summary>
        /// Gets the place somebody with no home lies down to sleep: on the ground in front of one of the businesses that stand about town.
        /// </summary>
        /// <param name="person">Who.</param>
        /// <returns>The place, which is always the same for the same person.</returns>
        public Site Roost(Person person)
        {
            List<Site> places = [.. town.AllOf(roosts[person.Id % roosts.Length])];
            return places.Count == 0 ? town.Base(0) : places[person.Id / roosts.Length % places.Count];
        }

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

        /// <summary>
        /// Gets where somebody sleeps: under the cult's roof for the faithful once it has one, otherwise their own, or the park for somebody with none.
        /// </summary>
        /// <param name="person">Who.</param>
        /// <param name="level">The rung of the prophet's homes.</param>
        /// <returns>The place.</returns>
        public int Lodging(Person person, int level)
            => person.IsFollower && level > 0 ? town.Base(level).Id : person.Home >= 0 ? person.Home : town.Base(0).Id;
    }
}
