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

    /// <summary>
    /// Initializes a new instance of the <see cref="TownMap"/> class, all grass.
    /// </summary>
    /// <param name="width">Columns.</param>
    /// <param name="height">Rows.</param>
    public TownMap(int width, int height)
    {
        Width = width;
        Height = height;
        ground = new Ground[width * height];
        blocked = new bool[width * height];
        siteAt = new int[width * height];
        Array.Fill(siteAt, -1);
    }

    /// <summary>Gets the number of columns.</summary>
    public int Width { get; }

    /// <summary>Gets the number of rows.</summary>
    public int Height { get; }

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
    /// Tells whether people can walk on a cell.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Whether it is open.</returns>
    public bool Walkable(GridCell cell)
        => Has(cell) && !blocked[Index(cell)] && ground[Index(cell)] != Ground.Water;

    /// <summary>
    /// Gets the place whose footprint covers a cell.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The place, or null.</returns>
    public Site? SiteAt(GridCell cell)
        => Has(cell) && siteAt[Index(cell)] >= 0 ? sites[siteAt[Index(cell)]] : null;

    /// <summary>
    /// Gets the first place of a kind.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The place.</returns>
    public Site First(SiteKind kind)
        => firsts[kind];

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
    /// Stands a prop on the map.
    /// </summary>
    /// <param name="prop">The prop.</param>
    public void Add(Prop prop)
    {
        props.Add(prop);
        if (!prop.Kind.Blocks)
        {
            return;
        }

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

    private int Index(GridCell cell)
        => (cell.Y * Width) + cell.X;
}
