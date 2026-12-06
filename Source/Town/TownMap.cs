namespace Markwardt.CultManager;

/// <summary>
/// The lie of the town: its ground, places and props. It is repeatable from the seed and never saved.
/// </summary>
internal sealed class TownMap
{
    private readonly Ground[] ground;
    private readonly bool[] blocked;
    private readonly int[] siteAt;
    private readonly List<Site> sites = [];
    private readonly List<Prop> props = [];
    private readonly Dictionary<SiteKind, Site> firsts = [];
    private readonly Dictionary<SiteKind, List<Site>> kinds = [];
    private readonly Dictionary<(SiteKind Kind, Vector2 From), Site?> nearest = [];
    private readonly (int X, int Y)[] sides = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    /// <summary>
    /// Initializes a new instance of the <see cref="TownMap"/> class, all grass.
    /// </summary>
    /// <param name="width">Columns.</param>
    /// <param name="height">Rows.</param>
    public TownMap(int width, int height)
    {
        Width = width;
        Height = height;
        Playable = new GridRegion(0, 0, width, height);
        ground = new Ground[width * height];
        blocked = new bool[width * height];
        siteAt = new int[width * height];
        Array.Fill(siteAt, -1);
    }

    /// <summary>Gets the number of columns.</summary>
    public int Width { get; }

    /// <summary>Gets the number of rows.</summary>
    public int Height { get; }

    /// <summary>Gets or sets the streets, which run across the whole map and on past its edge.</summary>
    public IReadOnlyList<Street> Streets { get; set; } = [];

    /// <summary>Gets or sets the part of the map that can be entered and chosen from: the rest is only for looks.</summary>
    public GridRegion Playable { get; set; }

    /// <summary>Gets the districts a large map is divided into, in order.</summary>
    public List<Quarter> Quarters { get; } = [];

    /// <summary>Gets the plots of the cult's land beside its home, which only the valley has.</summary>
    public List<Annex> Annexes { get; } = [];

    /// <summary>Gets the plots kept for the cult's public works, which only the valley has.</summary>
    public List<WorkPlot> Works { get; } = [];

    /// <summary>Gets the bays in the town square where the Saturday market sets up its stalls, each shut to walkers all week.</summary>
    public List<GridRegion> Pitches { get; } = [];

    /// <summary>Gets the buildings that stand past the edge of play, drawn but never chosen or entered.</summary>
    public List<Backdrop> Backdrops { get; } = [];

    /// <summary>Gets every place, indexed by identifier.</summary>
    public IReadOnlyList<Site> Sites => sites;

    /// <summary>Gets every prop.</summary>
    public IReadOnlyList<Prop> Props => props;

    /// <summary>
    /// Tells whether a cell is on the map.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Whether it is on the map.</returns>
    public bool Has(GridCell cell)
        => cell.X >= 0 && cell.Y >= 0 && cell.X < Width && cell.Y < Height;

    /// <summary>
    /// Gets the ground of a cell.
    /// </summary>
    /// <param name="cell">A cell on the map.</param>
    /// <returns>Its ground.</returns>
    public Ground GroundAt(GridCell cell)
        => ground[Index(cell)];

    /// <summary>
    /// Shuts a rectangle to walkers, for the part of the map that is only scenery.
    /// </summary>
    /// <param name="region">The rectangle.</param>
    public void Wall(GridRegion region)
    {
        for (int row = Math.Max(0, region.Y); row < Math.Min(Height, region.Y + region.Height); row++)
        {
            for (int column = Math.Max(0, region.X); column < Math.Min(Width, region.X + region.Width); column++)
            {
                blocked[(row * Width) + column] = true;
            }
        }
    }

    /// <summary>
    /// Tells whether people can walk on a cell.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Whether it is open.</returns>
    public bool Walkable(GridCell cell)
        => Has(cell) && !blocked[Index(cell)] && ground[Index(cell)] != Ground.Water;

    /// <summary>
    /// Gets a spot where it is open, or else the middle of the nearest cell that is.
    /// </summary>
    /// <param name="spot">The spot, in fractional cells.</param>
    /// <returns>An open spot.</returns>
    public Vector2 Nearest(Vector2 spot)
    {
        GridCell at = GridCell.At(spot);
        if (Walkable(at))
        {
            return spot;
        }

        for (int ring = 1; ring < Math.Max(Width, Height); ring++)
        {
            List<Vector2> open = [.. Enumerable.Range(-ring, (ring * 2) + 1)
                .SelectMany(step => new[] { at.Offset(step, -ring), at.Offset(step, ring), at.Offset(-ring, step), at.Offset(ring, step) })
                .Where(Walkable)
                .Select(cell => cell.Center)];
            if (open.Count > 0)
            {
                return open.MinBy(center => center.DistanceSquaredTo(spot));
            }
        }

        return spot;
    }

    /// <summary>
    /// Gets the place whose footprint covers a cell.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The place, or null.</returns>
    public Site? SiteAt(GridCell cell)
        => Has(cell) && siteAt[Index(cell)] >= 0 ? sites[siteAt[Index(cell)]] : null;

    /// <summary>
    /// Finds the district a place stands in.
    /// </summary>
    /// <param name="site">The place.</param>
    /// <returns>The number of the district, or -1 on a map without any.</returns>
    public int QuarterOf(Site site)
        => Quarters.FindIndex(quarter => quarter.Region.Contains(site.Origin));

    /// <summary>
    /// Gets the first place of a kind.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The place.</returns>
    public Site First(SiteKind kind)
        => firsts[kind];

    /// <summary>
    /// Finds the place of a kind that is nearest to a spot, which on a map with one of the kind is that one.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="from">The spot, in fractional cells.</param>
    /// <returns>The place, or null if there is none.</returns>
    public Site? Near(SiteKind kind, Vector2 from)
    {
        if (nearest.TryGetValue((kind, from), out Site? known))
        {
            return known;
        }

        Site? found = kinds.TryGetValue(kind, out List<Site>? same) ? (same.Count == 1 ? same[0] : same.MinBy(site => site.Center.DistanceSquaredTo(from))) : null;
        nearest[(kind, from)] = found;
        return found;
    }

    /// <summary>
    /// Gets every place of a kind.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The places.</returns>
    public IEnumerable<Site> AllOf(SiteKind kind)
        => sites.Where(site => site.Kind == kind);

    /// <summary>
    /// Lays ground over a rectangle.
    /// </summary>
    /// <param name="x">Lowest column.</param>
    /// <param name="y">Lowest row.</param>
    /// <param name="width">Columns covered.</param>
    /// <param name="height">Rows covered.</param>
    /// <param name="kind">The ground.</param>
    public void Pave(int x, int y, int width, int height, Ground kind)
    {
        for (int row = Math.Max(0, y); row < Math.Min(Height, y + height); row++)
        {
            for (int column = Math.Max(0, x); column < Math.Min(Width, x + width); column++)
            {
                ground[(row * Width) + column] = kind;
            }
        }
    }

    /// <summary>
    /// Stands a place on the map. A building blocks its footprint; open ground does not.
    /// </summary>
    /// <param name="type">Its kind.</param>
    /// <param name="origin">Its lowest cell.</param>
    /// <param name="name">Its name.</param>
    /// <param name="look">Which of its kind's pictures it wears.</param>
    /// <returns>The new place.</returns>
    public Site Add(SiteType type, GridCell origin, string name, int look = 0)
    {
        Site site = new() { Id = sites.Count, Type = type, Origin = origin, Name = name, Look = look };
        sites.Add(site);
        firsts.TryAdd(site.Kind, site);
        nearest.Clear();
        if (!kinds.TryGetValue(site.Kind, out List<Site>? same))
        {
            kinds[site.Kind] = same = [];
        }

        same.Add(site);
        for (int y = 0; y < type.Depth; y++)
        {
            for (int x = 0; x < type.Width; x++)
            {
                GridCell cell = origin.Offset(x, y);
                if (Has(cell))
                {
                    siteAt[Index(cell)] = site.Id;
                    blocked[Index(cell)] |= !type.Outdoor;
                }
            }
        }

        return site;
    }

    /// <summary>
    /// Stands a prop on the map. Only a bulky one blocks before the map is closed.
    /// </summary>
    /// <param name="prop">The prop.</param>
    public void Add(Prop prop)
    {
        props.Add(prop);
        if (prop.Kind.Bulky)
        {
            Block(prop);
        }
    }

    /// <summary>
    /// Marks the bays of the square where the Saturday market sets up. Done after the furnishing so that no prop moves: the stalls take plaza cells that nothing else stands on, with nothing standing in front or to either side (so that no table or tree crowds its awning), nearest the square's edge, and are kept apart.
    /// </summary>
    public void ReservePitches()
    {
        Site square = First(SiteKind.TownSquare);
        HashSet<GridCell> taken = [.. props.SelectMany(prop => Cells(prop.Cell.X, prop.Cell.Y, prop.Kind.Width, prop.Kind.Depth))];
        bool Free(GridCell cell)
            => Has(cell) && Walkable(cell) && !taken.Contains(cell) && GroundAt(cell) == Ground.Plaza;
        bool Clear(GridCell cell)
            => Has(cell) && Walkable(cell) && !taken.Contains(cell);
        int Edge(GridCell cell)
            => Math.Min(Math.Min(cell.X - square.Origin.X, square.Origin.X + square.Type.Width - 2 - cell.X), Math.Min(cell.Y - square.Origin.Y, square.Origin.Y + square.Type.Depth - 1 - cell.Y));

        List<GridCell> candidates = [.. Cells(square.Origin.X, square.Origin.Y, square.Type.Width - 1, square.Type.Depth)
            .Where(cell => Cells(cell.X, cell.Y, 2, 1).All(Free) && Cells(cell.X - 1, cell.Y, 4, 3).All(Clear))
            .OrderBy(Edge)
            .ThenBy(cell => cell.Y)
            .ThenBy(cell => cell.X)];
        foreach (GridCell cell in candidates)
        {
            if (Pitches.Count < 6 && Pitches.All(pitch => Math.Abs(pitch.X - cell.X) >= 4 || Math.Abs(pitch.Y - cell.Y) >= 3))
            {
                Pitches.Add(new GridRegion(cell.X, cell.Y, 2, 1));
            }
        }

        foreach (GridRegion pitch in Pitches)
        {
            Wall(pitch);
        }
    }

    /// <summary>
    /// Closes the map once everything is set down: all that stands on the ground becomes solid, and so does
    /// any ground that can then no longer be got to.
    /// </summary>
    public void Close()
    {
        foreach (Prop prop in props.Where(prop => prop.Kind.Solid))
        {
            Block(prop);
        }

        Seal();
    }

    private void Block(Prop prop)
    {
        for (int y = 0; y < prop.Kind.Depth; y++)
        {
            for (int x = 0; x < prop.Kind.Width; x++)
            {
                GridCell cell = prop.Cell.Offset(x, y);
                if (Has(cell))
                {
                    blocked[Index(cell)] = true;
                }
            }
        }
    }

    // Keeps the largest stretch of open ground, so that nobody is ever sent into a pocket with no way in. Steps
    // may not cut corners, so only cells side by side are joined.
    private void Seal()
    {
        HashSet<GridCell> seen = [];
        List<List<GridCell>> stretches = [];
        for (int index = 0; index < blocked.Length; index++)
        {
            GridCell start = new(index % Width, index / Width);
            if (!Walkable(start) || !seen.Add(start))
            {
                continue;
            }

            List<GridCell> stretch = [start];
            for (int next = 0; next < stretch.Count; next++)
            {
                foreach ((int x, int y) in sides)
                {
                    GridCell beside = stretch[next].Offset(x, y);
                    if (Walkable(beside) && seen.Add(beside))
                    {
                        stretch.Add(beside);
                    }
                }
            }

            stretches.Add(stretch);
        }

        foreach (GridCell cell in stretches.OrderByDescending(stretch => stretch.Count).Skip(1).SelectMany(stretch => stretch))
        {
            blocked[Index(cell)] = true;
        }
    }

    private int Index(GridCell cell)
        => (cell.Y * Width) + cell.X;

    private IEnumerable<GridCell> Cells(int x, int y, int w, int h)
        => from dy in Enumerable.Range(0, h) from dx in Enumerable.Range(0, w) select new GridCell(x + dx, y + dy);
}
