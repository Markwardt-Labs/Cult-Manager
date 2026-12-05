namespace Markwardt.CultManager;

/// <summary>
/// Dresses the places in town where something is being observed: around the ring where it is in the open, and
/// before the doors where it is behind them.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class CeremonyView(ICeremonies ceremonies, IGameSession session, ISpots spots, IIsometricProjection projection, ILivery livery, Node floor, Node things, Node above)
{
    // Where candles stand about an open gathering, in cells from its middle.
    private readonly float ring = 3.6f;
    private readonly Vector2[] doorway = [new(-1, 0), new(1, 0), new(-2, 0.5f), new(2, 0.5f), new(-3, 1), new(3, 1)];
    private readonly Vector2[] posts = [new(-4, 0.5f), new(4, 0.5f)];
    private readonly Dictionary<int, (Ceremony Held, CeremonyDressing Dressing)> dressed = [];

    /// <summary>
    /// Dresses and undresses places as ceremonies come and go, and animates them.
    /// </summary>
    /// <param name="delta">Real seconds that passed.</param>
    /// <param name="tint">The tint of the world.</param>
    public void Update(double delta, Color tint)
    {
        IReadOnlyDictionary<int, Ceremony> held = ceremonies.Current();
        foreach ((int site, (Ceremony was, CeremonyDressing dressing)) in dressed.ToList())
        {
            if (held.GetValueOrDefault(site) != was)
            {
                dressing.Remove();
                dressed.Remove(site);
            }
        }

        foreach ((int site, Ceremony ceremony) in held)
        {
            if (!dressed.ContainsKey(site))
            {
                dressed[site] = (ceremony, Dress(session.Town.Sites[site], ceremony));
            }
        }

        foreach ((Ceremony _, CeremonyDressing dressing) in dressed.Values)
        {
            dressing.Update(delta, tint);
        }
    }

    private CeremonyDressing Dress(Site site, Ceremony ceremony)
    {
        if (site.Type.Outdoor)
        {
            Vector2 middle = spots.Grounds(site);
            List<Vector2> round = Standing(Enumerable.Range(0, 10).Select(place => middle + (Vector2.FromAngle((place + 0.5f) * Mathf.Tau / 10) * ring)));
            List<Vector2> flags = Standing([middle + new Vector2(-ring, -1), middle + new Vector2(-1, -ring)]);
            return new CeremonyDressing(livery, ceremony, floor, things, above, projection.ToScreen(middle), round, flags, 64, ceremony >= Ceremony.Rite);
        }

        Vector2 door = site.Entrance.Center;
        return new CeremonyDressing(livery, ceremony, floor, things, above, projection.ToScreen(door), Standing(doorway.Select(offset => door + offset)), Standing(posts.Select(offset => door + offset)), 40, false);
    }

    private List<Vector2> Standing(IEnumerable<Vector2> wanted)
        => [.. wanted.Where(spot => session.Town.Walkable(GridCell.At(spot))).Select(projection.ToScreen)];
}
