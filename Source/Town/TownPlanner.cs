namespace Markwardt.CultManager;

/// <summary>
/// Lays out the small town: its streets, with every building and open space in the blocks between them.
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
    /// <param name="seed">The seed, which scatters the decorations, looks and names.</param>
    /// <returns>The town.</returns>
    TownMap Plan(int seed);
}

/// <inheritdoc />
internal sealed class TownPlanner(ISiteCatalog sites) : ITownPlanner
{
    private readonly int width = 188;
    private readonly int height = 172;
    // The rows of the car sheet anybody might own: all but the bus and the police cruiser.
    private readonly int[] parkable = [0, 1, 2, 3, 4, 5, 9, 10, 11, 12, 13, 14, 15];

    // Saves name places by position in this list: move entries, never reorder them. Strays and unevenness are meant.
    private readonly (SiteKind Kind, int X, int Y)[] layout =
    [
        (SiteKind.RadioStation, 4, 4), (SiteKind.House3, 18, 15),
        (SiteKind.House1, 39, 14), (SiteKind.House2, 48, 13), (SiteKind.House4, 55, 15), (SiteKind.House3, 64, 14),
        (SiteKind.House2, 40, 4), (SiteKind.House3, 49, 3), (SiteKind.House1, 58, 5),
        (SiteKind.House4, 83, 14), (SiteKind.House1, 94, 15), (SiteKind.House2, 104, 13),
        (SiteKind.House3, 83, 4), (SiteKind.House2, 91, 3), (SiteKind.House1, 157, 13),
        (SiteKind.Church, 125, 2), (SiteKind.Cemetery, 136, 6),
        (SiteKind.Nightclub, 5, 34), (SiteKind.House3, 19, 36), (SiteKind.Apartments, 16, 47), (SiteKind.Motel, 0, 47),
        (SiteKind.Convenience, 39, 33), (SiteKind.PawnShop, 49, 34), (SiteKind.Hardware, 58, 33),
        (SiteKind.Diner, 39, 49), (SiteKind.Laundromat, 51, 50), (SiteKind.Bar, 61, 49),
        (SiteKind.TownHall, 91, 32), (SiteKind.TownSquare, 84, 43),
        (SiteKind.FireStation, 126, 34), (SiteKind.PoliceStation, 129, 50),
        (SiteKind.GasStation, 15, 76), (SiteKind.House4, 4, 80), (SiteKind.AutoShop, 5, 90),
        (SiteKind.Bank, 39, 76), (SiteKind.Supermarket, 52, 74), (SiteKind.PrintShop, 39, 91), (SiteKind.House1, 51, 92), (SiteKind.House2, 61, 92),
        (SiteKind.Library, 83, 74), (SiteKind.PostOffice, 99, 76), (SiteKind.Newspaper, 85, 88), (SiteKind.Clinic, 100, 88),
        (SiteKind.School, 125, 74), (SiteKind.Warehouse, 127, 88),
        (SiteKind.Headquarters, 1, 111),
        (SiteKind.House1, 39, 123), (SiteKind.House2, 48, 124), (SiteKind.House3, 55, 125), (SiteKind.House4, 62, 123),
        (SiteKind.House3, 40, 113), (SiteKind.House2, 50, 111), (SiteKind.House1, 58, 112),
        (SiteKind.Park, 83, 111),
        (SiteKind.Factory, 126, 118),
        (SiteKind.Billboard, 4, 143), (SiteKind.Billboard, 158, 1), (SiteKind.Billboard, 181, 0), (SiteKind.Billboard, 22, 96),

        // Hillcrest, where the funds lives, and one old family that never moved there.
        (SiteKind.Mansion, 100, 2), (SiteKind.Mansion, 171, 9), (SiteKind.Mansion, 157, 35), (SiteKind.Mansion, 171, 33), (SiteKind.Mansion, 157, 50), (SiteKind.Mansion, 171, 49),

        // The newer streets east and south of the old town.
        (SiteKind.Cafe, 157, 76), (SiteKind.House1, 167, 78), (SiteKind.House3, 177, 76), (SiteKind.House2, 157, 90), (SiteKind.House4, 166, 91), (SiteKind.House3, 177, 89),
        (SiteKind.House1, 157, 112), (SiteKind.House2, 168, 111), (SiteKind.House4, 176, 113), (SiteKind.House3, 157, 123), (SiteKind.House1, 167, 124), (SiteKind.House2, 177, 122),
        (SiteKind.House4, 157, 145), (SiteKind.House1, 168, 143), (SiteKind.House2, 178, 146), (SiteKind.House2, 158, 160), (SiteKind.House3, 168, 161), (SiteKind.House1, 176, 159),
        (SiteKind.Cinema, 84, 144), (SiteKind.BurgerBar, 101, 146), (SiteKind.House1, 83, 161), (SiteKind.House3, 93, 162), (SiteKind.House2, 103, 160),
        (SiteKind.Gym, 127, 144), (SiteKind.Apartments, 129, 158),

        // The trailer park, one of whose trailers sits out by the radio mast.
        (SiteKind.Trailer, 17, 3), (SiteKind.Trailer, 39, 144), (SiteKind.Trailer, 47, 146), (SiteKind.Trailer, 55, 143),
        (SiteKind.Trailer, 63, 145), (SiteKind.Trailer, 40, 153), (SiteKind.Trailer, 48, 152), (SiteKind.Trailer, 56, 155),
        (SiteKind.Trailer, 63, 152), (SiteKind.Trailer, 39, 162), (SiteKind.Trailer, 47, 163), (SiteKind.Trailer, 57, 161),
    ];

    // Where each upgrade of the cult's home is built, round it on the lot's land.
    private readonly (Upgrade Upgrade, int X, int Y, int Width, int Depth)[] plots =
    [
        (Upgrade.TrainingYard, 15, 110, 8, 6), (Upgrade.PrintingPress, 23, 110, 5, 6),
        (Upgrade.RitualChamber, 15, 116, 7, 7), (Upgrade.Armory, 22, 116, 6, 4), (Upgrade.Safehouse, 22, 120, 6, 4),
        (Upgrade.Infirmary, 0, 126, 6, 5), (Upgrade.Dormitory, 9, 126, 8, 5), (Upgrade.Pantry, 17, 126, 7, 5),
        (Upgrade.BroadcastBooth, 24, 126, 3, 3), (Upgrade.Watchtower, 24, 129, 3, 3),
    ];

    // Where each lot, yard or garage forecourt is let through the pavement to the road, so that a car could drive in.
    private readonly (int X, int Y, int Width, int Depth, Ground Ground)[] gates =
    [
        (36, 44, 3, 2, Ground.Aisle), (68, 44, 4, 2, Ground.Aisle), (36, 59, 3, 2, Ground.Aisle), (68, 59, 4, 2, Ground.Aisle), (52, 62, 4, 2, Ground.Aisle),
        (36, 88, 3, 3, Ground.Aisle), (70, 88, 2, 3, Ground.Aisle), (47, 100, 4, 2, Ground.Aisle),
        (80, 85, 2, 3, Ground.Aisle), (114, 85, 2, 3, Ground.Aisle), (80, 97, 2, 3, Ground.Aisle), (114, 97, 2, 3, Ground.Aisle),
        (114, 35, 2, 3, Ground.Aisle), (112, 155, 4, 3, Ground.Aisle), (154, 86, 2, 3, Ground.Aisle),
        (8, 100, 3, 2, Ground.Aisle), (22, 100, 3, 2, Ground.Aisle), (13, 72, 2, 4, Ground.Aisle), (25, 72, 2, 4, Ground.Aisle),
        (24, 43, 6, 3, Ground.Aisle), (28, 57, 2, 3, Ground.Aisle), (12, 62, 4, 2, Ground.Aisle), (6, 21, 3, 3, Ground.Aisle),
        (122, 19, 2, 3, Ground.Aisle), (27, 129, 3, 2, Ground.Aisle),
        (122, 44, 2, 3, Ground.Aisle), (146, 44, 2, 3, Ground.Aisle), (122, 85, 2, 3, Ground.Aisle), (146, 85, 2, 3, Ground.Aisle),
        (122, 94, 2, 3, Ground.Aisle), (146, 94, 2, 3, Ground.Aisle),
        (122, 112, 2, 3, Ground.Aisle), (146, 112, 2, 3, Ground.Aisle), (122, 154, 2, 3, Ground.Aisle), (145, 154, 3, 3, Ground.Aisle),
        (122, 167, 2, 3, Ground.Aisle), (145, 167, 3, 3, Ground.Aisle),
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
        new(true, 22, 6), new(true, 62, 8), new(true, 100, 6),
        new(false, 28, 6), new(false, 70, 8), new(false, 114, 6),
        new(true, 132, 6), new(false, 146, 6),
    ];

    /// <inheritdoc />
    public TownMap Plan(int seed)
    {
        TownMap map = new(width, height);
        Random random = new(seed);
        PaveYards(map);
        PaveStreets(map);
        int house = random.Next(families.Length);
        Dictionary<SiteKind, int> built = [];
        foreach ((SiteKind kind, int x, int y) in layout)
        {
            SiteType type = sites.Get(kind);
            string name = kind switch
            {
                SiteKind.House1 or SiteKind.House2 or SiteKind.House3 or SiteKind.House4 or SiteKind.Mansion => $"{families[house++ % families.Length]} {type.Name}",
                SiteKind.Trailer => $"{type.Name} {map.AllOf(kind).Count() + 1}",
                SiteKind.Apartments when map.AllOf(kind).Any() => "Cedar Flats",
                _ => type.Name,
            };
            int count = built.GetValueOrDefault(kind);
            built[kind] = count + 1;
            // Looks are dealt round, so a kind shows all it has before repeating. The first flats keep their sign.
            int offset = kind == SiteKind.Apartments ? 0 : seed & 3;
            map.Add(type, new GridCell(x, y), name, (count + offset) % type.Looks);
        }

        Reserve(map);
        PaveSquare(map);
        PavePark(map);
        PaveCemetery(map);
        PavePaths(map);
        ReserveWorks(map);
        Furnish(map, random);
        ReservePitches(map);
        map.Streets = Streets;
        map.Close();
        return map;
    }

    // The cult's land round its home is laid out in plots, one for everything it can build, walled off to the people of the town.
    private void Reserve(TownMap map)
    {
        foreach ((Upgrade upgrade, int x, int y, int w, int d) in plots)
        {
            map.Annexes.Add(new Annex { Upgrade = upgrade, Origin = new GridCell(x, y), Width = w, Depth = d });
            map.Wall(new GridRegion(x, y, w, d));
        }
    }

    // Each public work gets the nearest bare, open ground beside its place, with a margin of walkable ground round it so that building it shuts nobody in.
    private void ReserveWorks(TownMap map)
    {
        Ground[] open = [Ground.Grass, Ground.Lawn, Ground.Dirt];
        HashSet<GridCell> used = [.. map.Annexes.SelectMany(annex => Area(annex.Origin.X, annex.Origin.Y, annex.Width, annex.Depth))];
        foreach (PublicWork work in Enum.GetValues<PublicWork>())
        {
            Site site = map.First(work.Site);
            (int w, int d) = (work.Structure.Width, work.Structure.Depth);
            bool Fits(GridCell origin)
                => Area(origin.X - 1, origin.Y - 1, w + 2, d + 2).All(cell => map.Has(cell) && map.Walkable(cell) && !used.Contains(cell) && map.SiteAt(cell) is null or { Type.Outdoor: true })
                    && Area(origin.X, origin.Y, w, d).All(cell => open.Contains(map.GroundAt(cell)))
                    && !Hidden(origin, w, d);

            // A building nearer the viewer over the same stretch of screen would stand in front of the work and hide it.
            bool Hidden(GridCell origin, int width, int depth)
                => map.Sites.Where(building => !building.Type.Outdoor).Any(building =>
                {
                    (int x0, int y0, int x1, int y1) = (building.Origin.X, building.Origin.Y, building.Origin.X + building.Type.Width, building.Origin.Y + building.Type.Depth);
                    int screen = origin.X - origin.Y;
                    return screen >= x0 - y1 - 1 - width && screen <= x1 - y0 + 1 + depth && x1 > origin.X && y1 > origin.Y && x0 + y0 > origin.X + origin.Y && x0 + y0 - (origin.X + origin.Y) < 14;
                });

            for (int ring = 3; ring < 20; ring++)
            {
                GridCell? found = null;
                for (int dy = -ring; dy <= ring && found is null; dy++)
                {
                    for (int dx = -ring; dx <= ring && found is null; dx++)
                    {
                        GridCell origin = site.Entrance.Offset(dx, dy);
                        found = Math.Max(Math.Abs(dx), Math.Abs(dy)) == ring && Fits(origin) ? origin : null;
                    }
                }

                if (found is GridCell plot)
                {
                    map.Works.Add(new WorkPlot { Work = work, Origin = plot, Width = w, Depth = d });
                    used.UnionWith(Area(plot.X - 1, plot.Y - 1, w + 2, d + 2));
                    break;
                }
            }
        }
    }

    private void PaveYards(TownMap map)
    {
        map.Pave(0, 0, width, height, Ground.Lawn);
        // Bare earth at the trailer park and the cult's lot, concrete about the works.
        map.Pave(38, 142, 32, 28, Ground.Dirt);
        map.Pave(0, 110, 28, 22, Ground.Dirt);
        map.Pave(124, 142, 21, 28, Ground.Concrete);
        map.Pave(13, 76, 14, 11, Ground.Concrete);
        map.Pave(4, 87, 16, 13, Ground.Concrete);
        map.Pave(124, 32, 22, 30, Ground.Concrete);
        map.Pave(124, 88, 22, 12, Ground.Concrete);
        map.Pave(124, 110, 22, 22, Ground.Concrete);
        map.Pave(82, 32, 32, 11, Ground.Sidewalk);
        map.Pave(38, 85, 14, 2, Ground.Sidewalk);
        map.Pave(52, 86, 18, 1, Ground.Sidewalk);
        // Every business has a lot of its own on the side its door faces, let through the kerb by a gate below.
        PaveParking(map, 39, 42, 29, 4, [0]);
        PaveParking(map, 39, 57, 29, 5, [1]);
        PaveParking(map, 4, 43, 20, 3, [1]);
        PaveParking(map, 0, 54, 28, 8, [2, 6]);
        PaveParking(map, 2, 13, 14, 8, [1, 5]);
        PaveParking(map, 124, 16, 12, 6, [1]);
        PaveParking(map, 105, 32, 9, 10, [1, 7]);
        PaveParking(map, 124, 43, 22, 7, [4]);
        PaveParking(map, 13, 84, 14, 3, [1]);
        PaveParking(map, 4, 87, 15, 3, [1]);
        PaveParking(map, 4, 99, 22, 1, []);
        PaveParking(map, 39, 87, 31, 4, [1]);
        PaveParking(map, 47, 91, 4, 9, [1, 5]);
        PaveParking(map, 82, 84, 32, 4, [1]);
        PaveParking(map, 82, 97, 32, 3, [1]);
        PaveParking(map, 124, 84, 22, 4, [1]);
        PaveParking(map, 124, 110, 22, 8, [1, 5]);
        PaveParking(map, 5, 129, 22, 3, [1]);
        PaveParking(map, 84, 154, 28, 4, [1]);
        PaveParking(map, 156, 85, 12, 5, [1]);
        PaveParking(map, 124, 153, 21, 5, [1]);
        PaveParking(map, 124, 166, 21, 4, [1]);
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
        map.Pave(x, y, park.Type.Width, park.Type.Depth, Ground.Lawn);
        map.Pave(x + 13, y, 3, park.Type.Depth + 1, Ground.Path);
        map.Pave(x, y + 13, park.Type.Width, 2, Ground.Path);
        map.Pave(x + 3, y + 3, 7, 6, Ground.Water);
        map.Pave(x + 4, y + 2, 5, 1, Ground.Water);
        map.Pave(x + 4, y + 9, 5, 1, Ground.Water);
    }

    private void PaveCemetery(TownMap map)
    {
        Site cemetery = map.First(SiteKind.Cemetery);
        map.Pave(cemetery.Origin.X, cemetery.Origin.Y, cemetery.Type.Width, cemetery.Type.Depth, Ground.Lawn);
        map.Pave(cemetery.Origin.X + 4, cemetery.Origin.Y, 1, cemetery.Type.Depth + 3, Ground.Path);
    }

    // Every door has a path to the pavement of a street, round whatever stands between.
    private void PavePaths(TownMap map)
    {
        foreach (Site site in map.Sites.Where(site => !site.Type.Outdoor))
        {
            Ground paving = site.Kind is SiteKind.House1 or SiteKind.House3 or SiteKind.Trailer ? Ground.Path : Ground.Sidewalk;
            foreach (GridCell cell in WayToStreet(map, site.Entrance))
            {
                if (map.GroundAt(cell) is Ground.Lawn or Ground.Grass or Ground.Dirt)
                {
                    map.Pave(cell.X, cell.Y, 1, 1, paving);
                }
            }
        }
    }

    // Straight out of the door where it can be, and with few corners otherwise.
    private IEnumerable<GridCell> WayToStreet(TownMap map, GridCell door)
    {
        (int X, int Y)[] steps = [(0, 1), (1, 0), (-1, 0), (0, -1)];
        float[] effort = [1f, 1.3f, 1.3f, 1.8f];
        PriorityQueue<(GridCell Cell, int Way), float> open = new();
        Dictionary<(GridCell Cell, int Way), (float Cost, (GridCell Cell, int Way) From)> best = new() { [(door, 0)] = (0, (door, 0)) };
        open.Enqueue((door, 0), 0);
        while (open.TryDequeue(out (GridCell Cell, int Way) here, out float cost))
        {
            if (cost > best[here].Cost)
            {
                continue;
            }

            if (Pavement(map, here.Cell))
            {
                List<GridCell> way = [];
                for ((GridCell Cell, int Way) step = here; step.Cell != door; step = best[step].From)
                {
                    way.Add(step.Cell);
                }

                way.Add(door);
                return way;
            }

            for (int turn = 0; turn < steps.Length; turn++)
            {
                GridCell next = here.Cell.Offset(steps[turn].X, steps[turn].Y);
                if (!map.Walkable(next) || map.SiteAt(next) is not null)
                {
                    continue;
                }

                // Ground already trodden is shared rather than doubled.
                float share = map.GroundAt(next) is Ground.Path or Ground.Sidewalk ? 0.7f : 1f;
                float total = cost + (effort[turn] * share) + (turn == here.Way ? 0f : 0.8f);
                if (!best.TryGetValue((next, turn), out (float Cost, (GridCell Cell, int Way) From) known) || total < known.Cost)
                {
                    best[(next, turn)] = (total, here);
                    open.Enqueue((next, turn), total);
                }
            }
        }

        return [];
    }

    private bool Pavement(TownMap map, GridCell cell)
        => map.Has(cell) && map.GroundAt(cell) == Ground.Sidewalk && Streets.Any(street =>
        {
            int across = street.AlongX ? cell.Y : cell.X;
            return across >= street.Start && across < street.End;
        });

    private void Furnish(TownMap map, Random random)
    {
        HashSet<GridCell> taken = [.. map.Annexes.SelectMany(annex => Area(annex.Origin.X, annex.Origin.Y, annex.Width, annex.Depth)), .. map.Works.SelectMany(plot => Area(plot.Origin.X, plot.Origin.Y, plot.Width, plot.Depth))];
        // Kept wholly clear before a door, and clear of anything solid further out, where crowds and fights gather.
        HashSet<GridCell> doorstep = [];
        HashSet<GridCell> forecourt = [];
        foreach (Site site in map.Sites)
        {
            taken.Add(site.Entrance);
            if (site.Type.Outdoor)
            {
                continue;
            }

            doorstep.UnionWith(Area(site.Entrance.X - 1, site.Entrance.Y, 3, 2));
            forecourt.UnionWith(Area(site.Entrance.X - 2, site.Entrance.Y, 5, 5));
        }

        // The ways from the doors, which nothing is set down on.
        HashSet<GridCell> ways = [.. map.Sites.Where(site => !site.Type.Outdoor).SelectMany(site => WayToStreet(map, site.Entrance)).Where(cell => !Pavement(map, cell))];

        int billboards = 0;
        foreach (Site billboard in map.AllOf(SiteKind.Billboard))
        {
            Put(PropKind.Billboard, billboard.Origin.X, billboard.Origin.Y, billboards++ % PropKind.Billboard.Looks);
        }

        FurnishSquare();
        FurnishPark();
        FurnishCemetery();
        Driveways();
        Traffic();
        Streetside();
        ParkCars();
        KeepLotsClear();
        foreach (Site site in map.Sites.Where(site => !site.Type.Outdoor).ToList())
        {
            Yard(site);
        }

        foreach (Site home in map.Sites.Where(site => site.Type.Residents > 0))
        {
            Bin(home);
        }

        Fill();

        void FurnishSquare()
        {
            Site square = map.First(SiteKind.TownSquare);
            (int x, int y) = (square.Origin.X, square.Origin.Y);
            Put(PropKind.Fountain, x + 12, y + 6);
            Put(PropKind.Soapbox, x + 18, y + 13);
            Put(PropKind.NewsStand, x + 24, y + 16);
            Put(PropKind.Statue, x + 4, y + 11);
            Put(PropKind.Obelisk, x + 23, y + 12);
            Set(PropKind.TreeOak, x, y, (3, 3), (6, 5), (21, 3), (24, 5));
            Set(PropKind.TreeMaple, x, y, (5, 2), (22, 5));
            Set(PropKind.Bench, x, y, (9, 5), (18, 5), (9, 11), (18, 11), (3, 13), (24, 10), (6, 16), (21, 16), (12, 3), (15, 3), (12, 12), (15, 12), (1, 16), (26, 16));
            Set(PropKind.Flowers, x, y, (1, 8), (26, 8), (4, 8), (23, 8));
            Set(PropKind.FlowersRed, x, y, (2, 4), (7, 3), (20, 4), (25, 3), (11, 7), (16, 7));
            Set(PropKind.FlowersBlue, x, y, (4, 6), (7, 6), (20, 6), (23, 3), (11, 9), (16, 9));
            Set(PropKind.Planter, x, y, (0, 0), (9, 0), (18, 0), (27, 0), (0, 12), (27, 12), (10, 16), (17, 16));
            Set(PropKind.StreetLight, x, y, (8, 3), (19, 3), (8, 14), (19, 14), (0, 6), (27, 6));
            Set(PropKind.CafeTable, x, y, (2, 1), (5, 1), (22, 1), (25, 1), (2, 11), (25, 13));
            Set(PropKind.TrashCan, x, y, (10, 3), (17, 14), (1, 13));
            Set(PropKind.BushRound, x, y, (2, 7), (7, 7), (20, 7), (25, 7));
            Set(PropKind.VendingMachine, x, y, (27, 2));
            Set(PropKind.StreetPlanter, x, y, (8, 1), (11, 1), (16, 1), (19, 1), (9, 8), (18, 8), (8, 17), (13, 17), (19, 17), (1, 4), (26, 4), (1, 15), (26, 12));
            Set(PropKind.CafeTable, x, y, (5, 9), (3, 10), (22, 9), (24, 11), (5, 14), (23, 15));
            Set(PropKind.Bench, x, y, (6, 10), (21, 10), (3, 16), (24, 14));
            Set(PropKind.BushRound, x, y, (10, 14), (17, 5), (10, 5), (14, 1), (7, 11), (20, 11));
            Set(PropKind.Bollard, x, y, (12, 17), (14, 17), (16, 17));
            Set(PropKind.PhoneBooth, x, y, (0, 2));
        }

        void FurnishPark()
        {
            Site park = map.First(SiteKind.Park);
            (int x, int y) = (park.Origin.X, park.Origin.Y);
            Put(PropKind.Gazebo, x + 20, y + 5);
            Set(PropKind.PicnicTable, x, y, (18, 16), (24, 16), (5, 16), (9, 17), (20, 1));
            Set(PropKind.Bench, x, y, (11, 6), (17, 11), (11, 3), (17, 4), (6, 12), (23, 12), (11, 17));
            Set(PropKind.Reeds, x, y, (2, 3), (2, 7), (10, 4), (10, 7), (4, 1), (7, 10), (3, 9), (9, 2));
            Set(PropKind.StreetLight, x, y, (12, 2), (17, 8), (12, 12), (17, 16), (2, 12), (27, 12));
            Set(PropKind.FlowersRed, x, y, (18, 4), (19, 9), (24, 4), (23, 10), (11, 11), (17, 12));
            Set(PropKind.FlowersBlue, x, y, (19, 4), (18, 8), (25, 8), (22, 10), (12, 11), (16, 17));
            Set(PropKind.Statue, x, y, (26, 2));
            Set(PropKind.Birdbath, x, y, (17, 2));
            Set(PropKind.Log, x, y, (1, 17));
            Set(PropKind.Stump, x, y, (27, 18));
            Set(PropKind.TrashCan, x, y, (12, 15), (17, 15));
            Scatter(x, y, park.Type.Width, park.Type.Depth, 150, [PropKind.TreeOak, PropKind.TreeBirch, PropKind.TreeAutumn, PropKind.TreeMaple, PropKind.TreeSapling, PropKind.Bush, PropKind.BushRound, PropKind.Flowers, PropKind.TallGrass, PropKind.Rock], [Ground.Lawn]);
        }

        void FurnishCemetery()
        {
            Site cemetery = map.First(SiteKind.Cemetery);
            (int x, int y) = (cemetery.Origin.X, cemetery.Origin.Y);
            Put(PropKind.TreeDead, x + 8, y);
            Put(PropKind.TreeDead, x, y + 12);
            Put(PropKind.Crypt, x, y);
            Set(PropKind.AngelStatue, x, y, (6, 0), (7, 12));
            Set(PropKind.Obelisk, x, y, (3, 0), (8, 6));
            for (int row = 3; row < cemetery.Type.Depth - 1; row += 2)
            {
                for (int column = 0; column < cemetery.Type.Width; column += 2)
                {
                    if (column != 4)
                    {
                        Put((PropKind)((int)PropKind.Gravestone1 + random.Next(3)), x + column, y + row);
                    }
                }
            }

            Scatter(x, y, cemetery.Type.Width, cemetery.Type.Depth, 14, [PropKind.Flowers, PropKind.TallGrass, PropKind.FlowersRed], [Ground.Lawn]);
        }

        void Traffic()
        {
            foreach (Street east in Streets.Where(street => street.AlongX))
            {
                foreach (Street south in Streets.Where(street => !street.AlongX))
                {
                    Put(PropKind.TrafficLight, south.Start, east.Start);
                    Put(PropKind.TrafficLight, south.End - 1, east.End - 1);
                }
            }
        }

        // Lamps, poles and what else lines a pavement. Everything stands by the curb or against the lots.
        void Streetside()
        {
            PropKind[] curb = [PropKind.TrashCan, PropKind.ParkingMeter, PropKind.ParkingMeter, PropKind.Bench, PropKind.StreetPlanter, PropKind.StreetPlanter, PropKind.Bollard, PropKind.Bollard, PropKind.BikeRack, PropKind.Hydrant];
            PropKind[] inner = [PropKind.StreetPlanter, PropKind.SandwichBoard, PropKind.VendingMachine, PropKind.PhoneBooth, PropKind.Atm, PropKind.Planter, PropKind.CafeTable];
            foreach ((Street street, int index) in Streets.Select((street, index) => (street, index)))
            {
                int length = street.AlongX ? width : height;
                List<Street> crossings = [.. Streets.Where(other => other.AlongX != street.AlongX)];
                bool Crossing(int along)
                    => crossings.Any(other => along >= other.Start - 1 && along <= other.End);

                for (int along = 4; along < length - 3; along += 12)
                {
                    if (Crossing(along))
                    {
                        continue;
                    }

                    bool near = along / 12 % 2 == 0;
                    PutAt(PropKind.StreetLight, street.AlongX, along, near ? street.Start : street.End - 1);
                    if (index is 0 or 2)
                    {
                        PutAt(PropKind.PowerPole, street.AlongX, along + 6, near ? street.End - 1 : street.Start);
                    }
                }

                foreach (bool near in new[] { true, false })
                {
                    for (int along = 6 + random.Next(4); along < length - 3; along += 3 + random.Next(4))
                    {
                        if (Crossing(along))
                        {
                            continue;
                        }

                        PutAt(curb[random.Next(curb.Length)], street.AlongX, along, near ? street.Road - 1 : street.Road + street.Asphalt);
                    }

                    for (int along = 9 + random.Next(9); along < length - 3; along += 11 + random.Next(12))
                    {
                        if (!Crossing(along))
                        {
                            PutAt(inner[random.Next(inner.Length)], street.AlongX, along, near ? street.Start : street.End - 1);
                        }
                    }
                }
            }

            Set(PropKind.BusShelter, 0, 0, (50, 61), (91, 61), (160, 61), (50, 99), (91, 131), (160, 99));
            Set(PropKind.NewsStand, 0, 0, (45, 61), (97, 61), (131, 62), (60, 100));
            Set(PropKind.Mailbox, 0, 0, (67, 61), (88, 99), (139, 99), (43, 131));
            foreach (Street east in Streets.Where(street => street.AlongX))
            {
                foreach (Street south in Streets.Where(street => !street.AlongX))
                {
                    Put(PropKind.StopSign, south.End, east.Start - 1);
                }
            }
        }

        // Nothing but the cars is set down on a lot's aisles and stalls.
        void KeepLotsClear()
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (map.GroundAt(new GridCell(x, y)) is Ground.Aisle or Ground.Parking)
                    {
                        taken.Add(new GridCell(x, y));
                    }
                }
            }
        }

        void ParkCars()
        {
            // Stalls are two cells wide, the painted line along the far edge of every other column.
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    GridCell cell = new(x, y);
                    if (map.GroundAt(cell) == Ground.Parking && map.Has(cell.Offset(0, 1)) && map.GroundAt(cell.Offset(0, 1)) == Ground.Parking
                        && map.GroundAt(cell.Offset(0, -1)) != Ground.Parking && random.Next(5) < 3)
                    {
                        Put(PropKind.ParkedInStall, x + 1, y, parkable[random.Next(parkable.Length)] + (16 * (int)(random.Next(2) == 0 ? Facing.NorthEast : Facing.SouthWest)));
                    }
                }
            }

            Site police = map.First(SiteKind.PoliceStation);
            Put(PropKind.ParkedAlongX, police.Origin.X - 3, police.Origin.Y + 2, 7 + (16 * (int)Facing.SouthEast));
            Put(PropKind.ParkedAlongX, police.Origin.X - 3, police.Origin.Y + 5, 7 + (16 * (int)Facing.SouthEast));
        }

        // Lots are let through the pavement, and every home gets a driveway down to the road, with a car on it unless it has a garage.
        void Driveways()
        {
            foreach ((int x, int y, int w, int d, Ground ground) in gates)
            {
                map.Pave(x, y, w, d, ground);
                taken.UnionWith(Area(x, y, w, d).Where(cell => map.Has(cell) && map.SiteAt(cell) is null));
            }

            // The trailer park has lanes of its own, which each trailer meets by a short drive.
            foreach (int lane in new[] { 150, 159, 168 })
            {
                Gate(36, lane, 36, 2, Ground.Aisle);
            }

            foreach (Site trailer in map.AllOf(SiteKind.Trailer).Where(site => site.Origin.X > 36 && site.Origin.Y > 140))
            {
                int front = trailer.Origin.Y + trailer.Type.Depth;
                int lane = new[] { 150, 159, 168 }.First(row => row + 1 >= front);
                if (front < lane)
                {
                    Gate(trailer.Origin.X + trailer.Type.Door, front, 2, lane - front, Ground.Concrete);
                }
            }

            foreach (Site home in map.Sites.Where(site => site.Kind is SiteKind.House1 or SiteKind.House2 or SiteKind.House3 or SiteKind.House4 or SiteKind.Mansion or SiteKind.Apartments or SiteKind.Motel
                || (site.Kind == SiteKind.Trailer && (site.Origin.X <= 36 || site.Origin.Y <= 140))))
            {
                // Each home has its own dice, so that where a car stands never shifts what is set down elsewhere.
                Random own = new((home.Origin.X * 7919) + home.Origin.Y);
                (int x, int y, int w, int d) = (home.Origin.X, home.Origin.Y, home.Type.Width, home.Type.Depth);
                bool parks = own.Next(10) < 7;
                int first = own.Next(2) == 0 ? -1 : 1;
                // A garage is driven to from its front, a flat or motel from a strip of its own, a house from beside it.
                (int Column, int Width, int Row, bool Car)[] approaches = home.Kind switch
                {
                    SiteKind.House4 => [(x, 3, y + d, false)],
                    SiteKind.Apartments => [(x + w - 2, 2, y + d, false)],
                    SiteKind.Motel => [(x + 8, 2, y + d, false)],
                    _ => [.. new[] { first, -first }.Select(side => side < 0 ? (x - 2, 2, y + d - 2, true) : (x + w, 2, y + d - 2, true))],
                };
                foreach ((int column, int width, int row, bool car) in approaches)
                {
                    if (!map.Has(new GridCell(column, row)) || map.GroundAt(new GridCell(column, row)) is Ground.Concrete or Ground.Aisle or Ground.Parking)
                    {
                        break;
                    }

                    List<GridCell>? route = Route(column, width, row);
                    if (route is null)
                    {
                        continue;
                    }

                    // A car stands on the strip, on the side nearest the house.
                    int near = column < x ? column + 1 : column;
                    if (car && parks)
                    {
                        Put(PropKind.ParkedAlongY, near, row, parkable[own.Next(parkable.Length)] + (16 * (int)Facing.SouthWest));
                    }

                    foreach (GridCell cell in route)
                    {
                        map.Pave(cell.X, cell.Y, 1, 1, Ground.Concrete);
                        taken.Add(cell);
                    }

                    break;
                }
            }
        }

        void Gate(int x, int y, int w, int d, Ground ground)
        {
            map.Pave(x, y, w, d, ground);
            taken.UnionWith(Area(x, y, w, d).Where(cell => map.Has(cell) && map.SiteAt(cell) is null));
        }

        // A drive from a strip down to the road or to a drive already laid, going straight where it can and turning where something stands in the way.
        List<GridCell>? Route(int column, int width, int row)
        {
            bool Free(GridCell cell)
                => map.Has(cell) && map.SiteAt(cell) is null && map.Walkable(cell) && !doorstep.Contains(cell) && (!taken.Contains(cell) || ways.Contains(cell))
                    && map.GroundAt(cell) is Ground.Lawn or Ground.Grass or Ground.Sidewalk or Ground.Dirt or Ground.Concrete or Ground.Path;
            bool Joins(GridCell cell)
                => map.Has(cell) && (Road(map.GroundAt(cell)) || (taken.Contains(cell) && map.GroundAt(cell) is Ground.Concrete or Ground.Aisle));
            GridCell[] steps = [new(0, 1), new(1, 0), new(-1, 0), new(0, -1)];
            GridCell start = new(column, row);
            if (!Free(start))
            {
                return null;
            }

            Dictionary<(GridCell Cell, int Way), int> costs = new() { [(start, 0)] = 0 };
            Dictionary<(GridCell Cell, int Way), (GridCell Cell, int Way)> from = [];
            PriorityQueue<(GridCell Cell, int Way), int> queue = new();
            queue.Enqueue((start, 0), 0);
            while (queue.TryDequeue(out (GridCell Cell, int Way) at, out int cost))
            {
                if (cost > costs[at] || cost > 90)
                {
                    continue;
                }

                for (int way = 0; way < steps.Length; way++)
                {
                    GridCell next = at.Cell.Offset(steps[way].X, steps[way].Y);
                    if (Joins(next))
                    {
                        List<GridCell> path = [at.Cell];
                        for ((GridCell Cell, int Way) back = at; from.TryGetValue(back, out (GridCell Cell, int Way) before); back = before)
                        {
                            path.Add(before.Cell);
                        }

                        List<GridCell> drive = [];
                        foreach (GridCell cell in path.Append(start))
                        {
                            for (int across = 0; across < width; across++)
                            {
                                GridCell wide = cell.Offset(across, 0);
                                if ((across == 0 || Free(wide)) && !drive.Contains(wide))
                                {
                                    drive.Add(wide);
                                }
                            }
                        }

                        return drive;
                    }

                    int total = cost + 1 + (way == at.Way || at.Cell == start ? 0 : 3);
                    if (Free(next) && (!costs.TryGetValue((next, way), out int known) || total < known))
                    {
                        costs[(next, way)] = total;
                        from[(next, way)] = at;
                        queue.Enqueue((next, way), total);
                    }
                }
            }

            return null;
        }

        // What belongs to each building, set about its sides and back.
        void Yard(Site site)
        {
            (int x, int y, int w, int d) = (site.Origin.X, site.Origin.Y, site.Type.Width, site.Type.Depth);
            switch (site.Kind)
            {
                case SiteKind.House1 or SiteKind.House2 or SiteKind.House3 or SiteKind.House4:
                    Put(PropKind.Mailbox, x + site.Type.Door + 2, y + d);
                    Put(PropKind.TrashCan, x + w, y + 1);
                    Behind(site, 4, [PropKind.Shed, PropKind.Pool, PropKind.PatioSet, PropKind.VegetableBed, PropKind.Clothesline, PropKind.Grill, PropKind.WoodPile, PropKind.Doghouse, PropKind.LawnChair]);
                    Around(site, 5, [PropKind.TreeOak, PropKind.TreeBirch, PropKind.TreeMaple, PropKind.TreeSapling, PropKind.Bush, PropKind.BushRound, PropKind.FlowersRed, PropKind.FlowersBlue, PropKind.Flowers]);
                    // The other houses come with fences of their own.
                    if (site.Kind is SiteKind.House2 or SiteKind.House4)
                    {
                        Border(site, random.Next(3) switch { 0 => PropKind.FenceX, 1 => PropKind.HedgeX, _ => null });
                    }

                    break;
                case SiteKind.Mansion:
                    Put(PropKind.Mailbox, x + site.Type.Door + 3, y + d);
                    Set(PropKind.BushRound, x, y, (0, d), (2, d), (w - 3, d), (w - 1, d));
                    Set(PropKind.FlowersRed, x, y, (1, d), (w - 2, d));
                    Behind(site, 3, [PropKind.Pool, PropKind.Statue, PropKind.PatioSet]);
                    Around(site, 8, [PropKind.TreeOak, PropKind.TreeBirch, PropKind.TreeMaple, PropKind.BushRound, PropKind.Planter, PropKind.FlowersBlue, PropKind.Birdbath]);
                    break;
                case SiteKind.Trailer:
                    Around(site, random.Next(3) == 0 ? 1 : 0, [PropKind.TyrePile]);
                    Around(site, 5, [PropKind.PropaneTank, PropKind.Flamingo, PropKind.LawnChair, PropKind.Clothesline, PropKind.Grill, PropKind.Barrel, PropKind.WoodPile, PropKind.Doghouse, PropKind.Rock]);
                    Put(PropKind.TrashCan, x + w, y + 1);
                    break;
                case SiteKind.Supermarket:
                    Around(site, 8, [PropKind.ShoppingCart, PropKind.Pallets, PropKind.Dumpster, PropKind.VendingMachine, PropKind.TrashCan]);
                    Set(PropKind.ShoppingCart, x, y, (w, d - 1), (w, d - 2), (-1, d - 1));
                    break;
                case SiteKind.Diner or SiteKind.Cafe or SiteKind.BurgerBar:
                    Set(PropKind.CafeTable, x, y, (0, d), (2, d), (w - 1, d), (w - 3, d));
                    Set(PropKind.SandwichBoard, x, y, (site.Type.Door + 2, d));
                    Around(site, 4, [PropKind.Dumpster, PropKind.TrashCan, PropKind.Crates, PropKind.Planter]);
                    break;
                case SiteKind.Bar or SiteKind.Nightclub or SiteKind.Cinema or SiteKind.Gym or SiteKind.Apartments or SiteKind.Motel or SiteKind.Laundromat or SiteKind.Convenience or SiteKind.PawnShop or SiteKind.PrintShop:
                    Around(site, 6, [PropKind.Dumpster, PropKind.TrashCan, PropKind.Crates, PropKind.VendingMachine, PropKind.Planter, PropKind.BikeRack, PropKind.Bench, PropKind.BushRound]);
                    break;
                case SiteKind.Warehouse or SiteKind.Hardware or SiteKind.AutoShop or SiteKind.Factory or SiteKind.GasStation:
                    Set(PropKind.Crates, x, y, (w, 2), (-1, d - 2));
                    Set(PropKind.Barrel, x, y, (w, 4));
                    Around(site, 14, [PropKind.Pallets, PropKind.Pipes, PropKind.Container, PropKind.StorageTank, PropKind.TyrePile, PropKind.Barrel, PropKind.Crates, PropKind.TrafficCone, PropKind.Dumpster]);
                    break;
                case SiteKind.RadioStation:
                    Around(site, 6, [PropKind.StorageTank, PropKind.Pipes, PropKind.TrashCan, PropKind.Bush, PropKind.Bench]);
                    break;
                case SiteKind.Church:
                    Set(PropKind.Flowers, x, y, (0, d), (w - 1, d), (1, d), (w - 2, d));
                    Around(site, 8, [PropKind.TreeBirch, PropKind.BushRound, PropKind.Bench, PropKind.FlowersBlue, PropKind.AngelStatue]);
                    break;
                case SiteKind.Bank or SiteKind.Library or SiteKind.TownHall or SiteKind.Clinic or SiteKind.PostOffice or SiteKind.Newspaper or SiteKind.School or SiteKind.FireStation or SiteKind.PoliceStation:
                    Set(PropKind.Bush, x, y, (0, d), (w - 1, d));
                    Around(site, 8, [PropKind.Planter, PropKind.Bench, PropKind.BushRound, PropKind.TreeSapling, PropKind.FlowersRed, PropKind.BikeRack, PropKind.Mailbox, PropKind.TrashCan]);
                    break;
                default:
                    break;
            }
        }

        // Every home keeps a bin of its own beside it, set down by hand where the yard's dice did not, with a clear way
        // from where one stands at it out to the paving, which nothing is set down on afterwards.
        void Bin(Site home)
        {
            int Gap(GridCell cell)
                => Math.Max(0, Math.Max(home.Origin.X - cell.X, cell.X - (home.Origin.X + home.Type.Width - 1)))
                    + Math.Max(0, Math.Max(home.Origin.Y - cell.Y, cell.Y - (home.Origin.Y + home.Type.Depth - 1)));

            foreach (Prop own in map.Props.Where(prop => prop.Kind is PropKind.TrashCan or PropKind.Dumpster && Gap(prop.Cell) <= 3))
            {
                if (new[] { own.Cell.Offset(0, own.Kind.Depth), own.Cell.Offset(own.Kind.Width, 0) }.Any(Reserve))
                {
                    return;
                }
            }

            PropKind[] kinds = home.Kind is SiteKind.Apartments or SiteKind.Motel ? [PropKind.Dumpster, PropKind.TrashCan] : [PropKind.TrashCan];
            foreach (PropKind kind in kinds)
            {
                for (int reach = 1; reach <= 6; reach++)
                {
                    foreach (GridCell cell in Area(home.Origin.X - reach, home.Origin.Y - reach, home.Type.Width + (reach * 2), home.Type.Depth + (reach * 2))
                        .Where(cell => Gap(cell) == reach)
                        .OrderBy(cell => cell.Y >= home.Origin.Y + home.Type.Depth ? 1 : 0)
                        .ThenBy(cell => cell.Y)
                        .ThenBy(cell => cell.X))
                    {
                        if (Put(kind, cell.X, cell.Y) && (Reserve(cell.Offset(0, kind.Depth)) || Reserve(cell.Offset(kind.Width, 0))))
                        {
                            return;
                        }
                    }
                }
            }
        }

        // Finds a way over bare ground from a cell to paving and keeps it clear.
        bool Reserve(GridCell front)
        {
            Dictionary<GridCell, GridCell> from = new() { [front] = front };
            Queue<GridCell> queue = new([front]);
            bool Bare(GridCell cell)
                => map.Has(cell) && map.Walkable(cell) && map.SiteAt(cell) is not { Type.Outdoor: false } && map.GroundAt(cell) != Ground.Water && (!taken.Contains(cell) || ways.Contains(cell) || map.GroundAt(cell) is Ground.Aisle or Ground.Parking);
            if (!Bare(front))
            {
                return false;
            }

            while (queue.TryDequeue(out GridCell cell) && from.Count < 400)
            {
                // Paving only counts as the street if it leads on, not into a pocket between props.
                if (map.GroundAt(cell) is Ground.Sidewalk or Ground.Aisle or Ground.Parking && new[] { cell.Offset(0, 1), cell.Offset(1, 0), cell.Offset(-1, 0), cell.Offset(0, -1) }.Any(next => next != from[cell] && Bare(next) && Pavement(map, next)))
                {
                    for (GridCell step = cell; ; step = from[step])
                    {
                        ways.Add(step);
                        if (step == front)
                        {
                            return true;
                        }
                    }
                }

                foreach (GridCell next in new[] { cell.Offset(0, 1), cell.Offset(1, 0), cell.Offset(-1, 0), cell.Offset(0, -1) })
                {
                    if (Bare(next) && from.TryAdd(next, cell))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            return false;
        }

        // Fence or hedge along the front of a lot, left open where the path is.
        void Border(Site site, PropKind? kind)
        {
            if (kind is not PropKind border)
            {
                return;
            }

            for (int column = 0; column < site.Type.Width; column++)
            {
                if (Math.Abs(column - site.Type.Door) > 1)
                {
                    GridCell cell = site.Origin.Offset(column, site.Type.Depth);
                    Put(border, cell.X, cell.Y);
                }
            }
        }

        // What a yard keeps out of sight of the street goes beside and behind the house.
        void Behind(Site site, int count, PropKind[] kinds)
        {
            for (int placed = 0, attempt = 0; placed < count && attempt < count * 8; attempt++)
            {
                PropKind kind = kinds[random.Next(kinds.Length)];
                int x = site.Origin.X - 3 + random.Next(site.Type.Width + 6);
                int y = site.Origin.Y - 4 + random.Next(site.Type.Depth + 2);
                placed += Put(kind, x, y) ? 1 : 0;
            }
        }

        // Tries to set a number of things down in the ring about a building.
        void Around(Site site, int count, PropKind[] kinds)
        {
            for (int placed = 0, attempt = 0; placed < count && attempt < count * 6; attempt++)
            {
                PropKind kind = kinds[random.Next(kinds.Length)];
                int x = site.Origin.X - 3 + random.Next(site.Type.Width + 6);
                int y = site.Origin.Y - 3 + random.Next(site.Type.Depth + 4);
                placed += Put(kind, x, y) ? 1 : 0;
            }
        }

        // Whatever ground is still bare gets something that suits it, thickly enough that no lot looks forgotten.
        void Fill()
        {
            PropKind[] green = [PropKind.TreeOak, PropKind.TreeBirch, PropKind.TreeMaple, PropKind.TreeAutumn, PropKind.TreePine, PropKind.TreeSapling, PropKind.Bush, PropKind.Bush, PropKind.BushRound, PropKind.Flowers, PropKind.FlowersRed, PropKind.FlowersBlue, PropKind.TallGrass, PropKind.Rock];
            PropKind[] wild = [PropKind.TreePine, PropKind.TreePine, PropKind.TreeOak, PropKind.TreeBirch, PropKind.Bush, PropKind.TallGrass, PropKind.Rock, PropKind.Stump, PropKind.Log];
            PropKind[] camp = [PropKind.Crates, PropKind.Barrel, PropKind.Cardboard, PropKind.Campfire, PropKind.ShoppingCart, PropKind.TallGrass, PropKind.TallGrass, PropKind.Rock, PropKind.TrashCan, PropKind.Stump, PropKind.Log, PropKind.WoodPile, PropKind.Clothesline];
            PropKind[] yard = [PropKind.Pallets, PropKind.Barrel, PropKind.Crates, PropKind.Pipes, PropKind.TrafficCone, PropKind.Dumpster, PropKind.Container, PropKind.StorageTank, PropKind.TyrePile, PropKind.Bollard];
            PropKind[] paved = [PropKind.Planter, PropKind.Bench, PropKind.BushRound, PropKind.CafeTable, PropKind.Bollard, PropKind.StreetPlanter, PropKind.FlowersRed];
            for (int y = 0; y < height; y += 2)
            {
                for (int x = 0; x < width; x += 2)
                {
                    GridCell cell = new(x + random.Next(2), y + random.Next(2));
                    if (!map.Has(cell) || map.SiteAt(cell) is not null || Pavement(map, cell))
                    {
                        continue;
                    }

                    PropKind[]? kinds = map.GroundAt(cell) switch
                    {
                        Ground.Lawn or Ground.Grass => random.Next(5) < 4 ? cell.X < 3 || cell.Y < 3 || cell.X >= width - 3 || cell.Y >= height - 3 ? wild : green : null,
                        Ground.Dirt => random.Next(5) < 2 ? camp : null,
                        Ground.Concrete => random.Next(4) == 0 ? yard : null,
                        Ground.Sidewalk => random.Next(6) == 0 ? paved : null,
                        _ => null,
                    };
                    if (kinds is not null)
                    {
                        Put(kinds[random.Next(kinds.Length)], cell.X, cell.Y);
                    }
                }
            }
        }

        void Set(PropKind kind, int x, int y, params ReadOnlySpan<(int X, int Y)> offsets)
        {
            foreach ((int dx, int dy) in offsets)
            {
                Put(kind, x + dx, y + dy);
            }
        }

        void PutAt(PropKind kind, bool alongX, int along, int across)
            => Put(kind, alongX ? along : across, alongX ? across : along);

        bool Put(PropKind kind, int x, int y, int? look = null)
        {
            List<GridCell> cells = [.. Area(x, y, kind.Width, kind.Depth)];
            bool billboard = kind == PropKind.Billboard;
            if (cells.Any(cell => !map.Has(cell) || taken.Contains(cell) || doorstep.Contains(cell) || ways.Contains(cell) || Road(map.GroundAt(cell))
                || map.GroundAt(cell) == Ground.Water || (!billboard && map.SiteAt(cell) is { Type.Outdoor: false })))
            {
                return false;
            }

            // Nothing solid in a forecourt or where it would part the open ground; stall cars have aisles beside them.
            if (kind.Bulky && !billboard && kind != PropKind.ParkedInStall && (cells.Any(forecourt.Contains) || Parts(x, y, kind.Width, kind.Depth)))
            {
                return false;
            }

            if (Tall(kind) && Screens(x, y))
            {
                return false;
            }

            taken.UnionWith(cells);
            map.Add(new Prop(kind, new GridCell(x, y), look ?? kind.LookAt(x, y)));
            return true;
        }

        // What can be walked round it must be one unbroken stretch, or whatever stands here could cut a way off.
        bool Parts(int x, int y, int w, int d)
        {
            GridCell[] round =
            [
                .. Enumerable.Range(x - 1, w + 1).Select(column => new GridCell(column, y - 1)),
                .. Enumerable.Range(y - 1, d + 1).Select(row => new GridCell(x + w, row)),
                .. Enumerable.Range(0, w + 1).Select(step => new GridCell(x + w - step, y + d)),
                .. Enumerable.Range(0, d + 1).Select(step => new GridCell(x - 1, y + d - step)),
            ];
            int stretches = Enumerable.Range(0, round.Length).Count(i => map.Walkable(round[i]) && !map.Walkable(round[(i + round.Length - 1) % round.Length]));
            return stretches > 1;
        }

        bool Road(Ground ground)
            => ground is Ground.Asphalt or Ground.YellowSouth or Ground.YellowEast or Ground.DashSouth or Ground.DashEast or Ground.CrossingX or Ground.CrossingY;

        bool Tall(PropKind kind)
            => kind is PropKind.TreeOak or PropKind.TreePine or PropKind.TreeBirch or PropKind.TreeAutumn or PropKind.TreeMaple or PropKind.TreeDead
                or PropKind.Container or PropKind.StorageTank or PropKind.Crypt;

        // Whether something tall here would stand between the eye and a building behind it.
        bool Screens(int x, int y)
            => Enumerable.Range(1, 3).Any(step => Building(x - step, y - step) || Building(x - step, y - step + 1) || Building(x - step + 1, y - step));

        bool Building(int x, int y)
            => map.SiteAt(new GridCell(x, y)) is { Type.Outdoor: false };

        void Scatter(int x, int y, int w, int h, int count, PropKind[] kinds, Ground[] open)
        {
            for (int i = 0; i < count; i++)
            {
                GridCell cell = new(x + random.Next(w), y + random.Next(h));
                PropKind kind = kinds[random.Next(kinds.Length)];
                // Nothing stands right beside a path, where it would hide whoever walks there.
                if (map.Has(cell) && open.Contains(map.GroundAt(cell)) && !taken.Contains(cell.Offset(0, 1)) && !taken.Contains(cell.Offset(1, 0)))
                {
                    Put(kind, cell.X, cell.Y);
                }
            }
        }
    }

    // Done after the furnishing so that no prop moves: the stalls take plaza cells that nothing else stands on, with nothing standing in front or to either side (so that no table or tree crowds its awning), nearest the square's edge, and are kept apart.
    private void ReservePitches(TownMap map)
    {
        Site square = map.First(SiteKind.TownSquare);
        HashSet<GridCell> taken = [.. map.Props.SelectMany(prop => Area(prop.Cell.X, prop.Cell.Y, prop.Kind.Width, prop.Kind.Depth))];
        bool Free(GridCell cell)
            => map.Has(cell) && map.Walkable(cell) && !taken.Contains(cell) && map.GroundAt(cell) == Ground.Plaza;
        bool Clear(GridCell cell)
            => map.Has(cell) && map.Walkable(cell) && !taken.Contains(cell);
        int Edge(GridCell cell)
            => Math.Min(Math.Min(cell.X - square.Origin.X, square.Origin.X + square.Type.Width - 2 - cell.X), Math.Min(cell.Y - square.Origin.Y, square.Origin.Y + square.Type.Depth - 1 - cell.Y));

        List<GridCell> candidates = [.. Area(square.Origin.X, square.Origin.Y, square.Type.Width - 1, square.Type.Depth)
            .Where(cell => Area(cell.X, cell.Y, 2, 1).All(Free) && Area(cell.X - 1, cell.Y, 4, 3).All(Clear))
            .OrderBy(Edge)
            .ThenBy(cell => cell.Y)
            .ThenBy(cell => cell.X)];
        foreach (GridCell cell in candidates)
        {
            if (map.Pitches.Count < 6 && map.Pitches.All(pitch => Math.Abs(pitch.X - cell.X) >= 4 || Math.Abs(pitch.Y - cell.Y) >= 3))
            {
                map.Pitches.Add(new GridRegion(cell.X, cell.Y, 2, 1));
            }
        }

        foreach (GridRegion pitch in map.Pitches)
        {
            map.Wall(pitch);
        }
    }

    private IEnumerable<GridCell> Area(int x, int y, int w, int h)
        => from dy in Enumerable.Range(0, h) from dx in Enumerable.Range(0, w) select new GridCell(x + dx, y + dy);
}
