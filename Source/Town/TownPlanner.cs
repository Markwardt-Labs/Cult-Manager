namespace Markwardt.CultManager;

/// <summary>
/// Lays out the small town: three streets each way, with every building and open space in the blocks
/// between them.
/// </summary>
internal interface ITownPlanner
{
    /// <summary>
    /// Gets the streets of the town.
    /// </summary>
    IReadOnlyList<Street> Streets { get; }

    /// <summary>
    /// Builds the town for a seed. The same seed always gives the same town.
    /// </summary>
    /// <param name="seed">The seed, which scatters the trees and names.</param>
    /// <returns>The town.</returns>
    TownMap Plan(int seed);
}

/// <inheritdoc />
internal sealed class TownPlanner(ISiteCatalog sites) : ITownPlanner
{
    private readonly int width = 212;
    private readonly int height = 196;

    private readonly (SiteKind Kind, int X, int Y)[] layout =
    [
        (SiteKind.RadioStation, 10, 16), (SiteKind.House3, 22, 20),
        (SiteKind.House1, 42, 19), (SiteKind.House2, 51, 19), (SiteKind.House4, 59, 19), (SiteKind.House3, 69, 20),
        (SiteKind.House2, 43, 8), (SiteKind.House3, 52, 9), (SiteKind.House1, 61, 8),
        (SiteKind.House4, 90, 19), (SiteKind.House1, 101, 19), (SiteKind.House2, 112, 19),
        (SiteKind.House3, 91, 9), (SiteKind.House2, 101, 8), (SiteKind.House1, 111, 8),
        (SiteKind.Church, 133, 12), (SiteKind.Cemetery, 144, 12),
        (SiteKind.Nightclub, 10, 40), (SiteKind.House3, 22, 41), (SiteKind.Motel, 10, 51), (SiteKind.Apartments, 12, 59),
        (SiteKind.Convenience, 42, 42), (SiteKind.PawnShop, 53, 42), (SiteKind.Hardware, 63, 41),
        (SiteKind.Diner, 41, 59), (SiteKind.Laundromat, 54, 59), (SiteKind.Bar, 65, 59),
        (SiteKind.TownHall, 98, 39), (SiteKind.TownSquare, 91, 49),
        (SiteKind.FireStation, 134, 41), (SiteKind.PoliceStation, 134, 55),
        (SiteKind.GasStation, 17, 82), (SiteKind.House4, 9, 92), (SiteKind.AutoShop, 10, 101),
        (SiteKind.Bank, 42, 82), (SiteKind.Supermarket, 57, 82), (SiteKind.PrintShop, 43, 101), (SiteKind.House1, 55, 102), (SiteKind.House2, 66, 102),
        (SiteKind.Library, 90, 82), (SiteKind.PostOffice, 107, 83), (SiteKind.Newspaper, 90, 101), (SiteKind.Clinic, 107, 101),
        (SiteKind.School, 134, 83), (SiteKind.Warehouse, 135, 99),
        (SiteKind.Headquarters, 11, 125),
        (SiteKind.House1, 42, 124), (SiteKind.House2, 52, 124), (SiteKind.House3, 60, 125), (SiteKind.House4, 67, 124),
        (SiteKind.House3, 43, 136), (SiteKind.House2, 52, 135), (SiteKind.House1, 61, 135),
        (SiteKind.Park, 90, 123),
        (SiteKind.Factory, 135, 126),
        (SiteKind.Billboard, 1, 65), (SiteKind.Billboard, 206, 65), (SiteKind.Billboard, 206, 108), (SiteKind.Billboard, 1, 108),

        // Hillcrest, where the money lives.
        (SiteKind.Mansion, 173, 12), (SiteKind.Mansion, 190, 12), (SiteKind.Mansion, 173, 43), (SiteKind.Mansion, 190, 43), (SiteKind.Mansion, 173, 56), (SiteKind.Mansion, 190, 56),

        // The newer streets east and south of the old town.
        (SiteKind.Cafe, 173, 83), (SiteKind.House1, 185, 83), (SiteKind.House3, 196, 84), (SiteKind.House2, 173, 100), (SiteKind.House4, 184, 101), (SiteKind.House3, 196, 101),
        (SiteKind.House1, 173, 124), (SiteKind.House2, 184, 124), (SiteKind.House4, 194, 124), (SiteKind.House3, 173, 138), (SiteKind.House1, 184, 138), (SiteKind.House2, 195, 138),
        (SiteKind.House4, 173, 161), (SiteKind.House1, 185, 161), (SiteKind.House2, 196, 161), (SiteKind.House2, 173, 178), (SiteKind.House3, 184, 178), (SiteKind.House1, 195, 178),
        (SiteKind.Cinema, 92, 161), (SiteKind.BurgerBar, 108, 162), (SiteKind.House1, 91, 178), (SiteKind.House3, 101, 178), (SiteKind.House2, 111, 178),
        (SiteKind.Gym, 135, 161), (SiteKind.Apartments, 137, 176),

        // The trailer park.
        (SiteKind.Trailer, 42, 162), (SiteKind.Trailer, 50, 162), (SiteKind.Trailer, 58, 162), (SiteKind.Trailer, 66, 162),
        (SiteKind.Trailer, 42, 171), (SiteKind.Trailer, 50, 171), (SiteKind.Trailer, 58, 171), (SiteKind.Trailer, 66, 171),
        (SiteKind.Trailer, 42, 180), (SiteKind.Trailer, 50, 180), (SiteKind.Trailer, 58, 180), (SiteKind.Trailer, 66, 180),

        // The tent camp.
        (SiteKind.Tent, 9, 163), (SiteKind.Tent, 15, 163), (SiteKind.Tent, 21, 163), (SiteKind.Tent, 26, 164),
        (SiteKind.Tent, 10, 170), (SiteKind.Tent, 16, 169), (SiteKind.Tent, 22, 170),
        (SiteKind.Tent, 8, 177), (SiteKind.Tent, 14, 176), (SiteKind.Tent, 20, 177), (SiteKind.Tent, 26, 176),
        (SiteKind.Tent, 11, 183), (SiteKind.Tent, 18, 184), (SiteKind.Tent, 24, 183),
    ];

    private readonly string[] families =
    [
        "Hale", "Briggs", "Moreno", "Kowalski", "Park", "Whitfield", "Dunn", "Okafor", "Lindqvist", "Mercer", "Santos", "Pruitt",
        "Vance", "Abbott", "Nguyen", "Carver", "Holloway", "Brandt", "Yates", "Rossi", "Fenwick", "Ames", "Sutter", "Greer",
        "Ashby", "Bell", "Castillo", "Dorsey", "Ellis", "Flores", "Grant", "Hughes", "Ibarra", "Jensen", "Kline", "Lowe",
        "Maddox", "Novak", "Ortiz", "Pace", "Quintero", "Ramsey", "Shaw", "Tate", "Ulrich", "Valdez", "Webb", "Zimmer",
        "Beaumont", "Carlisle", "Devereux", "Fairchild", "Harrington", "Kingsley", "Lancaster", "Montgomery",
    ];

    /// <inheritdoc />
    public IReadOnlyList<Street> Streets { get; } =
    [
        new(true, 28, 6), new(true, 68, 8), new(true, 112, 6),
        new(false, 30, 6), new(false, 76, 8), new(false, 122, 6),
        new(true, 148, 6), new(false, 160, 6),
    ];

    /// <inheritdoc />
    public TownMap Plan(int seed)
    {
        TownMap map = new(width, height);
        Random random = new(seed);
        PaveYards(map);
        PaveStreets(map);
        int house = random.Next(families.Length);
        foreach ((SiteKind kind, int x, int y) in layout)
        {
            SiteType type = sites.Get(kind);
            string name = kind switch
            {
                SiteKind.House1 or SiteKind.House2 or SiteKind.House3 or SiteKind.House4 or SiteKind.Mansion => $"{families[house++ % families.Length]} {type.Name}",
                SiteKind.Trailer or SiteKind.Tent => $"{type.Name} {map.AllOf(kind).Count() + 1}",
                SiteKind.Apartments when map.AllOf(kind).Any() => "Cedar Flats",
                _ => type.Name,
            };
            map.Add(type, new GridCell(x, y), name);
        }

        PaveSquare(map);
        PavePark(map);
        PaveCemetery(map);
        PavePaths(map);
        Furnish(map, random);
        return map;
    }

    private void PaveYards(TownMap map)
    {
        // Lots behind the houses are mown; the far margins stay wild.
        map.Pave(7, 6, width - 13, height - 12, Ground.Lawn);
        // Bare earth at the tent camp and the trailer park, concrete about the new businesses.
        map.Pave(7, 159, 23, 31, Ground.Dirt);
        map.Pave(40, 159, 36, 29, Ground.Dirt);
        map.Pave(88, 159, 34, 14, Ground.Concrete);
        map.Pave(132, 159, 28, 12, Ground.Concrete);
        PaveParking(map, 40, 49, 36, 10, [1, 6]);
        PaveParking(map, 55, 94, 21, 7, [1, 5]);
        map.Pave(8, 80, 22, 11, Ground.Concrete);
        map.Pave(8, 99, 22, 13, Ground.Concrete);
        map.Pave(8, 38, 22, 12, Ground.Concrete);
        map.Pave(132, 38, 22, 30, Ground.Concrete);
        map.Pave(132, 96, 22, 16, Ground.Concrete);
        map.Pave(132, 122, 22, 22, Ground.Concrete);
        map.Pave(88, 38, 34, 12, Ground.Sidewalk);
        map.Pave(40, 80, 16, 14, Ground.Sidewalk);
        map.Pave(8, 122, 22, 22, Ground.Dirt);
    }

    // Each stall tile paints one line, so stalls two cells wide and deep need unpainted tiles between and around them.
    private void PaveParking(TownMap map, int x, int y, int width, int depth, ReadOnlySpan<int> stallRows)
    {
        map.Pave(x, y, width, depth, Ground.Aisle);
        foreach (int row in stallRows)
        {
            for (int column = 0; column < width; column += 2)
            {
                map.Pave(x + column, y + row, 1, 2, Ground.Parking);
            }
        }
    }

    private void PaveStreets(TownMap map)
    {
        foreach (Street street in Streets)
        {
            int length = street.AlongX ? width : height;
            for (int along = 0; along < length; along++)
            {
                for (int across = street.Start; across < street.End; across++)
                {
                    GridCell cell = street.AlongX ? new(along, across) : new(across, along);
                    bool sidewalk = across < street.Road || across >= street.Road + street.Asphalt;
                    Ground kind = sidewalk ? Ground.Sidewalk : LaneGround(street, across - street.Road);
                    Street? cross = Streets.Where(other => other.AlongX != street.AlongX && along >= other.Start && along < other.End).Select(other => (Street?)other).FirstOrDefault();
                    if (cross is Street other)
                    {
                        bool crossSidewalk = along < other.Road || along >= other.Road + other.Asphalt;
                        kind = (sidewalk, crossSidewalk) switch
                        {
                            (true, true) => Ground.Sidewalk,
                            (true, false) => street.AlongX ? Ground.CrossingY : Ground.CrossingX,
                            (false, true) => street.AlongX ? Ground.CrossingX : Ground.CrossingY,
                            _ => Ground.Asphalt,
                        };
                    }

                    map.Pave(cell.X, cell.Y, 1, 1, kind);
                }
            }
        }
    }

    private Ground LaneGround(Street street, int row)
    {
        if (street.HasCenterLine(row))
        {
            return street.AlongX ? Ground.YellowSouth : Ground.YellowEast;
        }

        if (street.HasLaneLine(row))
        {
            return street.AlongX ? Ground.DashSouth : Ground.DashEast;
        }

        return Ground.Asphalt;
    }

    private void PaveSquare(TownMap map)
    {
        Site square = map.First(SiteKind.TownSquare);
        map.Pave(square.Origin.X, square.Origin.Y, square.Type.Width, square.Type.Depth + 1, Ground.Plaza);
        map.Pave(square.Origin.X + 2, square.Origin.Y + 2, 6, 5, Ground.Lawn);
        map.Pave(square.Origin.X + 20, square.Origin.Y + 2, 6, 5, Ground.Lawn);
    }

    private void PavePark(TownMap map)
    {
        Site park = map.First(SiteKind.Park);
        (int x, int y) = (park.Origin.X, park.Origin.Y);
        map.Pave(x, y, park.Type.Width, park.Type.Depth, Ground.Grass);
        map.Pave(x + 13, y, 3, park.Type.Depth + 1, Ground.Path);
        map.Pave(x, y + 13, park.Type.Width, 2, Ground.Path);
        map.Pave(x + 3, y + 3, 7, 6, Ground.Water);
        map.Pave(x + 4, y + 2, 5, 1, Ground.Water);
        map.Pave(x + 4, y + 9, 5, 1, Ground.Water);
    }

    private void PaveCemetery(TownMap map)
    {
        Site cemetery = map.First(SiteKind.Cemetery);
        map.Pave(cemetery.Origin.X, cemetery.Origin.Y, cemetery.Type.Width, cemetery.Type.Depth, Ground.Grass);
        map.Pave(cemetery.Origin.X + 4, cemetery.Origin.Y, 1, cemetery.Type.Depth + 3, Ground.Path);
    }

    private void PavePaths(TownMap map)
    {
        foreach (Site site in map.Sites.Where(site => !site.Type.Outdoor))
        {
            for (int step = 0; step < 8; step++)
            {
                GridCell cell = site.Entrance.Offset(0, step);
                if (!map.Walkable(cell) || map.GroundAt(cell) is not (Ground.Lawn or Ground.Grass or Ground.Dirt))
                {
                    break;
                }

                map.Pave(cell.X, cell.Y, 1, 1, Ground.Path);
            }
        }
    }

    private void Furnish(TownMap map, Random random)
    {
        HashSet<GridCell> taken = [.. map.Sites.Select(site => site.Entrance)];
        foreach (Site billboard in map.AllOf(SiteKind.Billboard))
        {
            Put(PropKind.Billboard, billboard.Origin.X, billboard.Origin.Y);
        }

        Site square = map.First(SiteKind.TownSquare);
        (int sx, int sy) = (square.Origin.X, square.Origin.Y);
        Put(PropKind.Fountain, sx + 12, sy + 6);
        Put(PropKind.Soapbox, sx + 18, sy + 13);
        Put(PropKind.NewsStand, sx + 24, sy + 16);
        foreach ((int dx, int dy) in new[] { (3, 3), (6, 5), (21, 3), (24, 5) })
        {
            Put(PropKind.TreeOak, sx + dx, sy + dy);
        }

        foreach ((int dx, int dy) in new[] { (9, 5), (18, 5), (9, 11), (18, 11), (3, 13), (24, 10), (6, 16), (21, 16) })
        {
            Put(PropKind.Bench, sx + dx, sy + dy);
        }

        foreach ((int dx, int dy) in new[] { (1, 8), (26, 8), (4, 8), (23, 8) })
        {
            Put(PropKind.Flowers, sx + dx, sy + dy);
        }

        Site park = map.First(SiteKind.Park);
        (int px, int py) = (park.Origin.X, park.Origin.Y);
        Put(PropKind.Gazebo, px + 20, py + 5);
        Put(PropKind.PicnicTable, px + 18, py + 16);
        Put(PropKind.PicnicTable, px + 24, py + 16);
        Put(PropKind.PicnicTable, px + 5, py + 16);
        Put(PropKind.Bench, px + 11, py + 6);
        Put(PropKind.Bench, px + 17, py + 11);
        Scatter(px, py, park.Type.Width, park.Type.Depth, 55, [PropKind.TreeOak, PropKind.TreeBirch, PropKind.TreeAutumn, PropKind.Bush, PropKind.Flowers]);

        Site cemetery = map.First(SiteKind.Cemetery);
        for (int y = 1; y < cemetery.Type.Depth - 1; y += 3)
        {
            for (int x = 0; x < cemetery.Type.Width; x += 2)
            {
                if (x != 4)
                {
                    Put((PropKind)((int)PropKind.Gravestone1 + random.Next(3)), cemetery.Origin.X + x, cemetery.Origin.Y + y);
                }
            }
        }

        Put(PropKind.TreeDead, cemetery.Origin.X + 8, cemetery.Origin.Y);
        Put(PropKind.TreeDead, cemetery.Origin.X, cemetery.Origin.Y + 12);

        foreach (Site site in map.Sites.ToList())
        {
            (int x, int y, int w, int d) = (site.Origin.X, site.Origin.Y, site.Type.Width, site.Type.Depth);
            switch (site.Kind)
            {
                case SiteKind.House1 or SiteKind.House2 or SiteKind.House3 or SiteKind.House4:
                    Put(PropKind.Mailbox, x + site.Type.Door + 2, y + d + 1);
                    Put(random.Next(2) == 0 ? PropKind.TreeOak : PropKind.TreeBirch, x - 1, y + random.Next(d));
                    Put(PropKind.Bush, x + w, y + d - 1);
                    Put(PropKind.TrashCan, x + w, y + 1);
                    break;
                case SiteKind.Mansion:
                    Put(PropKind.Mailbox, x + site.Type.Door + 3, y + d + 1);
                    Put(PropKind.TreeOak, x - 1, y + random.Next(d - 1));
                    Put(PropKind.TreeBirch, x + w, y + random.Next(d - 3));
                    foreach (int along in new[] { 0, 2, w - 3, w - 1 })
                    {
                        Put(PropKind.Bush, x + along, y + d);
                    }

                    Put(PropKind.Flowers, x + 1, y + d);
                    Put(PropKind.Flowers, x + w - 2, y + d);
                    Put(PropKind.TrashCan, x + w, y + d - 2);
                    break;
                case SiteKind.Trailer:
                    Put(random.Next(2) == 0 ? PropKind.Barrel : PropKind.Rock, x - 1, y + 1);
                    Put(PropKind.TrashCan, x + w, y + 1);
                    break;
                case SiteKind.Tent:
                    Put(random.Next(3) switch { 0 => PropKind.Barrel, 1 => PropKind.Crates, _ => PropKind.TrashCan }, x + w, y + 1);
                    break;
                case SiteKind.Supermarket or SiteKind.Diner or SiteKind.Factory or SiteKind.Apartments or SiteKind.BurgerBar or SiteKind.Cafe or SiteKind.Cinema or SiteKind.Gym:
                    Put(PropKind.Dumpster, x + w, y + 1);
                    Put(PropKind.TrashCan, x + w, y + d - 1);
                    break;
                case SiteKind.Warehouse or SiteKind.Hardware or SiteKind.AutoShop:
                    Put(PropKind.Crates, x + w, y + 2);
                    Put(PropKind.Barrel, x + w, y + 4);
                    Put(PropKind.Crates, x - 1, y + d - 2);
                    break;
                case SiteKind.PostOffice:
                    Put(PropKind.Mailbox, x + w, y + d);
                    break;
                case SiteKind.Church:
                    Put(PropKind.Flowers, x, y + d);
                    Put(PropKind.Flowers, x + w - 1, y + d);
                    break;
                case SiteKind.Bank or SiteKind.Library or SiteKind.TownHall or SiteKind.Clinic:
                    Put(PropKind.Bush, x, y + d);
                    Put(PropKind.Bush, x + w - 1, y + d);
                    Put(PropKind.NewsStand, x + w, y + d - 1);
                    break;
                default:
                    break;
            }
        }

        foreach (Street street in Streets)
        {
            int length = street.AlongX ? width : height;
            for (int along = 5; along < length - 3; along += 12)
            {
                if (Streets.Any(other => other.AlongX != street.AlongX && along >= other.Start - 1 && along <= other.End))
                {
                    continue;
                }

                bool near = along / 12 % 2 == 0;
                int across = near ? street.Start : street.End - 1;
                PutAt(PropKind.StreetLight, street.AlongX, along, across);
                if (along % 36 == 5)
                {
                    PutAt(PropKind.Hydrant, street.AlongX, along + 3, across);
                }

                if (street.Start is 28 or 112)
                {
                    PutAt(PropKind.PowerPole, street.AlongX, along + 6, near ? street.End - 1 : street.Start);
                }
            }
        }

        foreach (Street east in Streets.Where(street => street.AlongX))
        {
            foreach (Street south in Streets.Where(street => !street.AlongX))
            {
                Put(PropKind.TrafficLight, south.Start, east.Start);
                Put(PropKind.TrafficLight, south.End - 1, east.End - 1);
            }
        }

        Scatter(0, 0, width, 5, 190, [PropKind.TreePine, PropKind.TreePine, PropKind.TreeOak, PropKind.Bush, PropKind.Rock]);
        Scatter(0, height - 5, width, 5, 190, [PropKind.TreePine, PropKind.TreeOak, PropKind.TreeAutumn, PropKind.Bush]);
        Scatter(0, 0, 6, height, 190, [PropKind.TreePine, PropKind.TreeOak, PropKind.TreeBirch, PropKind.Bush]);
        Scatter(width - 5, 0, 5, height, 170, [PropKind.TreePine, PropKind.TreePine, PropKind.TreeAutumn, PropKind.Rock]);
        Scatter(7, 6, width - 14, height - 12, 420, [PropKind.TreeOak, PropKind.Bush, PropKind.Bush, PropKind.Flowers], [Ground.Lawn]);

        void PutAt(PropKind kind, bool alongX, int along, int across)
            => Put(kind, alongX ? along : across, alongX ? across : along);

        void Put(PropKind kind, int x, int y)
        {
            List<GridCell> cells = [.. from dy in Enumerable.Range(0, kind.Depth) from dx in Enumerable.Range(0, kind.Width) select new GridCell(x + dx, y + dy)];
            bool billboard = kind == PropKind.Billboard;
            if (cells.Any(cell => !map.Has(cell) || taken.Contains(cell) || map.GroundAt(cell) == Ground.Water || (!billboard && map.SiteAt(cell) is { Type.Outdoor: false })))
            {
                return;
            }

            taken.UnionWith(cells);
            map.Add(new Prop(kind, new GridCell(x, y)));
        }

        void Scatter(int x, int y, int w, int h, int count, PropKind[] kinds, Ground[]? only = null)
        {
            Ground[] open = only ?? [Ground.Grass, Ground.Lawn];
            for (int i = 0; i < count; i++)
            {
                GridCell cell = new(x + random.Next(w), y + random.Next(h));
                PropKind kind = kinds[random.Next(kinds.Length)];
                // Nothing stands right beside a door or a path, where it would hide whoever walks there.
                if (map.Has(cell) && open.Contains(map.GroundAt(cell)) && !taken.Contains(cell.Offset(0, 1)) && !taken.Contains(cell.Offset(1, 0))
                    && (map.SiteAt(cell) is null || map.SiteAt(cell)!.Kind == SiteKind.Park))
                {
                    Put(kind, cell.X, cell.Y);
                }
            }
        }
    }
}
