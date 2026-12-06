namespace Markwardt.CultManager;

/// <summary>
/// Flies the cult's colours outside every business and office it holds: a banner on a pole and a candle either side
/// of the door.
/// </summary>
/// <param name="session">The game.</param>
/// <param name="projection">The projection.</param>
/// <param name="livery">The pictures in the cult's colours.</param>
/// <param name="entities">The y-sorted layer.</param>
[ExcludeFromCodeCoverage]
internal sealed class HeldDecor(IGameSession session, IIsometricProjection projection, ILivery livery, Node entities)
{
    private readonly Dictionary<int, List<Node2D>> flown = [];
    private readonly Vector2[] reaches = [new(2.5f, 0.3f), new(3.5f, 0.3f), new(2.5f, 1.2f), new(3.5f, 1.2f), new(4.5f, 0.3f), new(4.5f, 1.2f), new(2.5f, 2.2f), new(3.5f, 2.2f), new(5.5f, 0.3f)];
    private readonly float every = 0.5f;
    private TownMap? town;
    private float since;

    /// <summary>
    /// Puts decorations up at places newly held and takes them down at places lost.
    /// </summary>
    /// <param name="delta">The seconds since the last call.</param>
    public void Update(double delta)
    {
        since += (float)delta;
        if (town == session.Town && since < every)
        {
            return;
        }

        since = 0;
        if (town != session.Town)
        {
            Clear();
            town = session.Town;
        }

        HashSet<int> held = [.. session.Holds.Where(site => site >= 0 && site < session.Town.Sites.Count && session.Town.Sites[site] is { Type.Outdoor: false, Kind: not SiteKind.Headquarters })];
        foreach (int site in flown.Keys.Where(site => !held.Contains(site)).ToList())
        {
            flown[site].ForEach(node => node.QueueFree());
            flown.Remove(site);
        }

        foreach (int site in held.Where(site => !flown.ContainsKey(site)))
        {
            flown[site] = Fly(session.Town.Sites[site]);
        }
    }

    private void Clear()
    {
        foreach (List<Node2D> nodes in flown.Values)
        {
            nodes.ForEach(node => node.QueueFree());
        }

        flown.Clear();
    }

    private List<Node2D> Fly(Site site)
    {
        List<Node2D> nodes = [];
        Vector2 door = site.Entrance.Center;
        Texture2D candle = livery.Prop(PropKind.Candles);
        foreach (float way in new[] { -1f, 1f })
        {
            Vector2? found = reaches.Select(reach => new Vector2(reach.X * way, reach.Y)).Where(reach => session.Town.Walkable(GridCell.At(door + reach))).Cast<Vector2?>().FirstOrDefault();
            if (found is not Vector2 offset)
            {
                continue;
            }

            Node2D pole = new() { Position = projection.ToScreen(door + offset).Round() };
            pole.AddChild(new Line2D { Points = [Vector2.Zero, new Vector2(0, -40)], Width = 2, DefaultColor = new Color(0.25f, 0.17f, 0.12f) });
            pole.AddChild(new Sprite2D { Texture = livery.Banner(), Centered = false, Position = new Vector2(-10, -40) });
            entities.AddChild(pole);
            nodes.Add(pole);

            Vector2 beside = door + (offset * 0.75f) + new Vector2(0, 0.3f);
            if (session.Town.Walkable(GridCell.At(beside)))
            {
                Node2D light = new() { Position = projection.ToScreen(beside).Round() };
                light.AddChild(new Sprite2D { Texture = candle, Centered = false, Offset = new Vector2(-16, 8 - candle.GetHeight()) });
                entities.AddChild(light);
                nodes.Add(light);
            }
        }

        return nodes;
    }
}
