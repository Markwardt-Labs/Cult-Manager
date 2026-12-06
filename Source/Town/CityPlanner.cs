namespace Markwardt.CultManager;

/// <summary>
/// Lays out the city: a grid of wide boulevards and streets whose inner part, nine districts of four blocks, is played in,
/// and whose outer part is only the look of more city beyond. Every block is packed from corner to corner with towers, two
/// rows deep with an alley between, the town's small businesses each standing as one large building.
/// </summary>
internal interface ICityPlanner
{
    /// <summary>
    /// Gets the streets of the city.
    /// </summary>
    IReadOnlyList<Street> Streets { get; }

    /// <summary>
    /// Gets the districts, in order: three rows of three, north to south and west to east.
    /// </summary>
    IReadOnlyList<DistrictPlan> Districts { get; }

    /// <summary>
    /// Builds the city for a seed. The same seed always gives the same city.
    /// </summary>
    /// <param name="seed">The seed, which scatters the looks, names and decorations.</param>
    /// <returns>The city.</returns>
    TownMap Plan(int seed);
}

/// <inheritdoc />
internal sealed class CityPlanner(ISiteCatalog sites) : ICityPlanner
{
    private readonly int boulevard = 18;
    private readonly int crossStreet = 14;
    private readonly int blockWidth = 38;
    private readonly int blockDepth = 30;
    private readonly int rowDepth = 13;
    private readonly int alley = 4;
    private readonly int smallest = 11;
    private readonly int slack = 6;
    private readonly int acrossPeriod = 56;
    private readonly int downPeriod = 44;
    private readonly int streetCount = 9;
    private readonly int firstInner = 1;
    private readonly int lastInner = 6;
    private readonly SiteKind[] skyline = [SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Bank, SiteKind.Warehouse, SiteKind.Supermarket, SiteKind.Factory, SiteKind.Hardware, SiteKind.Cinema, SiteKind.Library, SiteKind.Clinic, SiteKind.Motel, SiteKind.Newspaper, SiteKind.Gym, SiteKind.Mansion];
    private readonly string[] families =
    [
        "Hale", "Briggs", "Moreno", "Kowalski", "Park", "Whitfield", "Dunn", "Okafor", "Lindqvist", "Mercer", "Santos", "Pruitt", "Vance", "Abbott", "Nguyen", "Carver",
        "Holloway", "Brandt", "Yates", "Rossi", "Fenwick", "Ames", "Sutter", "Greer", "Ashby", "Bell", "Castillo", "Dorsey", "Ellis", "Flores", "Grant", "Hughes",
    ];

    private readonly string[] adjectives =
    [
        "Golden", "Velvet", "Iron", "Silver", "Crimson", "Midnight", "Harbor", "Union", "Liberty", "Empire", "Crown", "Anchor", "Lantern", "Raven", "Echo", "Marble",
    ];

    private readonly SiteKind[] anywhere = [SiteKind.Apartments, SiteKind.Apartments, SiteKind.Cafe, SiteKind.Bar, SiteKind.Diner, SiteKind.Convenience, SiteKind.PawnShop, SiteKind.Laundromat, SiteKind.PrintShop, SiteKind.BurgerBar, SiteKind.GasStation, SiteKind.Gym, SiteKind.Hardware, SiteKind.Cinema, SiteKind.AutoShop, SiteKind.Warehouse, SiteKind.Bank, SiteKind.Nightclub];

    private List<Street>? streets;

    /// <inheritdoc />
    public IReadOnlyList<Street> Streets => streets ??= StreetList();

    /// <inheritdoc />
    public IReadOnlyList<DistrictPlan> Districts { get; } =
    [
        new()
        {
            Name = "Harbor Row", Seat = SiteKind.Warehouse, Features = [], Held = Hold.Tide,
            Required = [SiteKind.Tent, SiteKind.Tent, SiteKind.Tent, SiteKind.Tent, SiteKind.Warehouse, SiteKind.Warehouse, SiteKind.Factory, SiteKind.Bar, SiteKind.Diner, SiteKind.PawnShop, SiteKind.Laundromat, SiteKind.Apartments, SiteKind.Hardware, SiteKind.AutoShop, SiteKind.Apartments, SiteKind.GasStation, SiteKind.Apartments, SiteKind.Apartments],
            Filler = [SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Warehouse, SiteKind.Laundromat],
        },
        new()
        {
            Name = "Old Quarter", Seat = SiteKind.Church, Features = [SiteKind.Church, SiteKind.Cemetery], Held = Hold.Order,
            Required = [SiteKind.Library, SiteKind.Clinic, SiteKind.School, SiteKind.Cafe, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Convenience],
            Filler = [SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Cafe, SiteKind.PawnShop],
        },
        new()
        {
            Name = "Hillcrest Heights", Seat = SiteKind.Mansion, Features = [], Held = Hold.Gilded,
            Required = [SiteKind.Mansion, SiteKind.Mansion, SiteKind.Mansion, SiteKind.Motel, SiteKind.Cafe, SiteKind.Bank, SiteKind.Mansion, SiteKind.Mansion, SiteKind.Gym, SiteKind.Mansion],
            Filler = [SiteKind.Mansion, SiteKind.Mansion, SiteKind.Mansion, SiteKind.Mansion, SiteKind.Mansion, SiteKind.Cafe],
        },
        new()
        {
            Name = "Mill Town", Seat = SiteKind.Factory, Features = [], Held = Hold.Ashen,
            Required = [SiteKind.Factory, SiteKind.Factory, SiteKind.Warehouse, SiteKind.Apartments, SiteKind.Apartments, SiteKind.AutoShop, SiteKind.Bar, SiteKind.GasStation, SiteKind.FireStation, SiteKind.Diner, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments],
            Filler = [SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Warehouse, SiteKind.Diner],
        },
        new()
        {
            Name = "Central Square", Seat = SiteKind.TownHall, Features = [SiteKind.TownSquare], Held = Hold.Order,
            Required = [SiteKind.TownHall, SiteKind.PoliceStation, SiteKind.Bank, SiteKind.Newspaper, SiteKind.RadioStation, SiteKind.PostOffice, SiteKind.Apartments, SiteKind.Cafe, SiteKind.Apartments, SiteKind.Apartments],
            Filler = [SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Cafe, SiteKind.Diner],
        },
        new()
        {
            Name = "Neon Mile", Seat = SiteKind.Nightclub, Features = [], Held = Hold.Ashen,
            Required = [SiteKind.Nightclub, SiteKind.Bar, SiteKind.Cinema, SiteKind.BurgerBar, SiteKind.Nightclub, SiteKind.Gym, SiteKind.Apartments, SiteKind.Bar, SiteKind.Convenience, SiteKind.Apartments, SiteKind.Apartments],
            Filler = [SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.BurgerBar, SiteKind.Bar],
        },
        new()
        {
            Name = "Southside Flats", Seat = SiteKind.Bar, Features = [SiteKind.Headquarters], Held = Hold.Cult,
            Required = [SiteKind.Apartments, SiteKind.Bar, SiteKind.Apartments, SiteKind.Diner, SiteKind.Laundromat, SiteKind.Apartments, SiteKind.PrintShop, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments],
            Filler = [SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Convenience],
        },
        new()
        {
            Name = "Market Street", Seat = SiteKind.Supermarket, Features = [], Held = Hold.Free,
            Required = [SiteKind.Supermarket, SiteKind.Convenience, SiteKind.Hardware, SiteKind.PrintShop, SiteKind.Cafe, SiteKind.GasStation, SiteKind.Apartments, SiteKind.Cinema, SiteKind.Apartments, SiteKind.Apartments],
            Filler = [SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Convenience, SiteKind.Cafe],
        },
        new()
        {
            Name = "Greenfield", Seat = SiteKind.Park, Features = [SiteKind.Park], Held = Hold.Free,
            Required = [SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Cafe, SiteKind.Diner, SiteKind.Apartments, SiteKind.Convenience],
            Filler = [SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Apartments, SiteKind.Cafe],
        },
    ];

    private int Width => (acrossPeriod * (streetCount - 1)) + boulevard;

    private int Height => (downPeriod * (streetCount - 1)) + crossStreet;

    /// <inheritdoc />
    public TownMap Plan(int seed)
    {
        TownMap map = new(Width, Height);
        Random random = new(seed + 77);
        map.Pave(0, 0, Width, Height, Ground.Concrete);
        PaveStreets(map, [.. Streets]);
        map.Streets = Streets;
        map.Playable = new GridRegion(acrossPeriod * firstInner, downPeriod * firstInner, (acrossPeriod * (lastInner - firstInner + 1)) + boulevard, (downPeriod * (lastInner - firstInner + 1)) + crossStreet);

        int[] order = [6, 7, 8, 3, 4, 5, 0, 1, 2];
        Dictionary<SiteKind, int> built = [];
        foreach (int district in order)
        {
            PlanDistrict(map, random, district, built);
        }

        for (int quarter = 0; quarter < Districts.Count; quarter++)
        {
            int column = quarter % 3;
            int row = quarter / 3;
            GridRegion region = new(acrossPeriod * (firstInner + (column * 2)), downPeriod * (firstInner + (row * 2)), acrossPeriod * 2, downPeriod * 2);
            region = column == 2 ? region with { Width = region.Width + boulevard } : region;
            region = row == 2 ? region with { Height = region.Height + crossStreet } : region;
            Site? seat = map.Sites.FirstOrDefault(site => region.Contains(site.Origin) && site.Kind == Districts[quarter].Seat);
            map.Quarters.Add(new Quarter(Districts[quarter].Name, region, seat?.Id ?? -1));
        }

        PlanRing(map, random);
        map.Wall(new GridRegion(0, 0, map.Playable.X, Height));
        map.Wall(new GridRegion(map.Playable.X + map.Playable.Width, 0, Width - map.Playable.X - map.Playable.Width, Height));
        map.Wall(new GridRegion(0, 0, Width, map.Playable.Y));
        map.Wall(new GridRegion(0, map.Playable.Y + map.Playable.Height, Width, Height - map.Playable.Y - map.Playable.Height));
        Furnish(map, random);
        map.Close();
        return map;
    }

    private List<Street> StreetList()
    {
        List<Street> streets = [];
        for (int i = 0; i < streetCount; i++)
        {
            streets.Add(new Street(true, downPeriod * i, 8, 3));
        }

        for (int i = 0; i < streetCount; i++)
        {
            streets.Add(new Street(false, acrossPeriod * i, 12, 3));
        }

        return streets;
    }

    private void PaveStreets(TownMap map, List<Street> all)
    {
        foreach (Street street in all)
        {
            int length = street.AlongX ? Width : Height;
            for (int along = 0; along < length; along++)
            {
                for (int across = street.Start; across < street.End; across++)
                {
                    GridCell cell = street.AlongX ? new(along, across) : new(across, along);
                    bool sidewalk = across < street.Road || across >= street.Road + street.Asphalt;
                    Ground kind = sidewalk ? Ground.Sidewalk : LaneGround(street, across - street.Road);
                    Street? cross = all.Where(other => other.AlongX != street.AlongX && along >= other.Start && along < other.End).Select(other => (Street?)other).FirstOrDefault();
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
        => street.HasCenterLine(row) ? (street.AlongX ? Ground.YellowSouth : Ground.YellowEast)
            : street.HasLaneLine(row) ? (street.AlongX ? Ground.DashSouth : Ground.DashEast)
            : Ground.Asphalt;

    private void PlanDistrict(TownMap map, Random random, int district, Dictionary<SiteKind, int> built)
    {
        DistrictPlan plan = Districts[district];
        List<SiteKind> required = [.. plan.Required];
        Queue<SiteKind> features = new(plan.Features);
        for (int k = 0; k < 4; k++)
        {
            int blockColumn = firstInner + ((district % 3) * 2) + (k % 2);
            int blockRow = firstInner + ((district / 3) * 2) + (k / 2);
            int x = (acrossPeriod * blockColumn) + boulevard;
            int y = (downPeriod * blockRow) + crossStreet;
            map.Pave(x, y, blockWidth, blockDepth, Ground.Concrete);
            int taken = 0;
            if (features.Count > 0 && (k == 0 || (plan.Features.Count > 1 && k == 1)))
            {
                SiteType type = sites.Metropolitan(features.Peek());
                bool corner = type.Kind is SiteKind.Headquarters or SiteKind.Cemetery;
                Feature(map, features.Dequeue(), x, y, corner, built);
                if (!corner)
                {
                    continue;
                }

                taken = type.Width;
            }

            map.Pave(x, y + rowDepth, blockWidth, alley, Ground.Sidewalk);
            if (required.Contains(SiteKind.Tent))
            {
                Camp(map, required, x, y, built, random);
            }

            Row(map, random, plan, required, x, y, false, built, 0);
            Row(map, random, plan, required, x, y, true, built, taken);
        }
    }

    private void Camp(TownMap map, List<SiteKind> required, int x, int y, Dictionary<SiteKind, int> built, Random random)
    {
        for (int tent = 0; tent < 4 && required.Remove(SiteKind.Tent); tent++)
        {
            Add(map, SiteKind.Tent, new GridCell(x + 3 + (tent * 6), y + rowDepth), built, random);
        }
    }

    private void Row(TownMap map, Random random, DistrictPlan plan, List<SiteKind> required, int x, int y, bool back, Dictionary<SiteKind, int> built, int start)
    {
        int cursor = x + start;
        int end = x + blockWidth;
        while (end - cursor >= smallest)
        {
            int room = end - cursor;
            int index = required.FindIndex(next => Fits(next, room));
            SiteKind kind;
            if (index >= 0)
            {
                kind = required[index];
                required.RemoveAt(index);
            }
            else
            {
                SiteKind[] options = [.. plan.Filler.Where(next => Fits(next, room) && built.GetValueOrDefault(next) < Cap(next))];
                options = options.Length > 0 ? options : [.. anywhere.Where(next => Fits(next, room) && built.GetValueOrDefault(next) < Cap(next))];
                                if (options.Length == 0)
                {
                    break;
                }

                kind = options[random.Next(options.Length)];
            }

            SiteType placed = sites.Metropolitan(kind);
            Add(map, kind, new GridCell(cursor, back ? y + blockDepth - placed.Depth : y), built, random);
            cursor += placed.Width;
        }
    }

    private int Cap(SiteKind kind)
        => kind switch
        {
            SiteKind.Apartments or SiteKind.Mansion => int.MaxValue,
            SiteKind.Bar or SiteKind.Cafe or SiteKind.Convenience => 3,
            SiteKind.Diner or SiteKind.PawnShop or SiteKind.BurgerBar or SiteKind.Warehouse or SiteKind.Factory or SiteKind.Bank => 3,
            SiteKind.Laundromat or SiteKind.PrintShop or SiteKind.GasStation or SiteKind.AutoShop or SiteKind.Gym or SiteKind.Hardware or SiteKind.Cinema or SiteKind.Nightclub => 2,
            _ => 1,
        };

    private bool Fits(SiteKind kind, int room)
    {
        SiteType type = sites.Metropolitan(kind);
        int rest = room - type.Width;
        return type.Depth <= rowDepth && rest >= 0 && (rest <= slack || rest >= smallest);
    }

    private void Feature(TownMap map, SiteKind kind, int x, int y, bool corner, Dictionary<SiteKind, int> built)
    {
        SiteType type = sites.Metropolitan(kind);
        GridCell origin = corner ? new GridCell(x, y + blockDepth - type.Depth) : new GridCell(x + ((blockWidth - type.Width) / 2), y + blockDepth - type.Depth - 3);
        Random none = new(0);
        Site site = Add(map, kind, origin, built, none);
        switch (kind)
        {
            case SiteKind.Park:
                map.Pave(origin.X, origin.Y, type.Width, type.Depth, Ground.Lawn);
                map.Pave(origin.X + 13, origin.Y, 3, type.Depth + 1, Ground.Path);
                map.Pave(origin.X, origin.Y + 13, type.Width, 2, Ground.Path);
                map.Pave(origin.X + 3, origin.Y + 3, 7, 6, Ground.Water);
                map.Pave(origin.X + 4, origin.Y + 2, 5, 1, Ground.Water);
                map.Pave(origin.X + 4, origin.Y + 9, 5, 1, Ground.Water);
                break;
            case SiteKind.TownSquare:
                map.Pave(origin.X, origin.Y, type.Width, type.Depth + 1, Ground.Plaza);
                map.Pave(origin.X + 2, origin.Y + 2, 6, 5, Ground.Lawn);
                map.Pave(origin.X + 20, origin.Y + 2, 6, 5, Ground.Lawn);
                break;
            case SiteKind.Cemetery:
                map.Pave(origin.X, origin.Y, type.Width, type.Depth, Ground.Lawn);
                map.Pave(origin.X + 4, origin.Y, 1, type.Depth, Ground.Path);
                break;
            default:
                map.Pave(site.Entrance.X, site.Entrance.Y, 1, Math.Max(0, y + blockDepth - site.Entrance.Y), Ground.Path);
                break;
        }
    }

    private Site Add(TownMap map, SiteKind kind, GridCell origin, Dictionary<SiteKind, int> built, Random random)
    {
        SiteType type = sites.Metropolitan(kind);
        int count = built.GetValueOrDefault(kind);
        built[kind] = count + 1;
        string name = NameOf(type, count, map);
        return map.Add(type, origin, name, (count + random.Next(type.Looks)) % type.Looks);
    }

    private string NameOf(SiteType type, int count, TownMap map)
        => type.Kind switch
        {
            SiteKind.House1 or SiteKind.House2 or SiteKind.House3 or SiteKind.House4 => $"{families[(count * 7) % families.Length]} {type.Name}",
            SiteKind.Mansion => $"{adjectives[(count * 5) % adjectives.Length]} Penthouse",
            SiteKind.Apartments => count == 0 ? "Maple Tower" : $"{adjectives[(count * 5) % adjectives.Length]} {(count % 2 == 0 ? "Tower" : "Heights")}",
            SiteKind.Motel => count == 0 ? type.Name : $"{adjectives[(count * 3) % adjectives.Length]} Hotel",
            SiteKind.TownHall => "City Hall",
            SiteKind.PoliceStation => count == 0 ? type.Name : $"{adjectives[(count * 3) % adjectives.Length]} Precinct",
            SiteKind.FireStation => $"Engine Company {count + 1}",
            SiteKind.Church => count == 0 ? "St. Veridian Cathedral" : $"{adjectives[count % adjectives.Length]} Chapel",
            SiteKind.School => count == 0 ? type.Name : $"{families[(count * 3) % families.Length]} High School",
            SiteKind.Library => count == 0 ? type.Name : $"{families[count % families.Length]} Library",
            SiteKind.Clinic => count == 0 ? type.Name : $"St. {families[count % families.Length]} Clinic",
            SiteKind.PostOffice => count == 0 ? type.Name : $"Station {(char)('A' + count)} Post Office",
            SiteKind.RadioStation => "WCTY 101.3 Radio",
            SiteKind.Newspaper => "The City Chronicle",
            SiteKind.Park => count == 0 ? "Willow Park" : "Greenfield Commons",
            SiteKind.TownSquare => "Central Square",
            SiteKind.Cemetery => "Old Quarter Cemetery",
            SiteKind.Warehouse => $"Pier {count + 1} Depot",
            SiteKind.Factory => $"{families[(count * 5) % families.Length]} Mills",
            SiteKind.Headquarters or SiteKind.Billboard or SiteKind.Tent or SiteKind.Trailer => type.Name,
            SiteKind.Nightclub => count == 0 ? type.Name : $"Club {adjectives[(count * 3) % adjectives.Length]}",
            SiteKind.Supermarket => count == 0 ? type.Name : $"{families[(count * 3) % families.Length]} Market",
            SiteKind.Bank => count == 0 ? "First Harvest Bank" : $"{adjectives[(count * 3) % adjectives.Length]} Trust Bank",
            _ => count == 0 ? sites.Get(type.Kind).Name : $"{families[(count * 3) % families.Length]}'s {Noun(type.Kind)}",
        };

    private string Noun(SiteKind kind)
        => kind switch
        {
            SiteKind.Diner => "Diner",
            SiteKind.Cafe => "Cafe",
            SiteKind.Bar => "Tap",
            SiteKind.Hardware => "Hardware",
            SiteKind.PawnShop => "Pawn",
            SiteKind.Laundromat => "Laundry",
            SiteKind.Convenience => "Corner Shop",
            SiteKind.AutoShop => "Auto",
            SiteKind.BurgerBar => "Burgers",
            SiteKind.Gym => "Gym",
            SiteKind.PrintShop => "Print",
            SiteKind.GasStation => "Gas",
            SiteKind.Cinema => "Cinema",
            _ => "Place",
        };

    // The grid goes on past the edge of play with a skyline of towers that are never chosen or entered.
    private void PlanRing(TownMap map, Random random)
    {
        for (int bj = 0; bj < streetCount - 1; bj++)
        {
            for (int bi = 0; bi < streetCount - 1; bi++)
            {
                if (bi >= firstInner && bi <= lastInner && bj >= firstInner && bj <= lastInner)
                {
                    continue;
                }

                int x = (acrossPeriod * bi) + boulevard;
                int y = (downPeriod * bj) + crossStreet;
                foreach (bool back in new[] { false, true })
                {
                    int cursor = x;
                    int end = x + blockWidth;
                    while (end - cursor >= smallest)
                    {
                        SiteType[] options = [.. skyline.Select(sites.Metropolitan).Where(type => type.Depth <= rowDepth && end - cursor - type.Width is var rest && rest >= 0 && (rest <= slack || rest >= smallest))];
                        if (options.Length == 0)
                        {
                            break;
                        }

                        SiteType type = options[random.Next(options.Length)];
                        map.Backdrops.Add(new Backdrop(type, new GridCell(cursor, back ? y + blockDepth - type.Depth : y), random.Next(type.Looks)));
                        cursor += type.Width;
                    }
                }
            }
        }
    }

    private void Furnish(TownMap map, Random random)
    {
        HashSet<GridCell> taken = [];
        foreach (Site site in map.Sites)
        {
            taken.Add(site.Entrance);
            foreach (GridCell cell in Area(site.Entrance.X - 1, site.Entrance.Y, 3, 2))
            {
                taken.Add(cell);
            }
        }

        foreach (Street east in map.Streets.Where(street => street.AlongX))
        {
            foreach (Street south in map.Streets.Where(street => !street.AlongX))
            {
                Put(PropKind.TrafficLight, south.Start, east.Start);
                Put(PropKind.TrafficLight, south.End - 1, east.End - 1);
                if (map.Playable.Contains(new GridCell(south.Start, east.Start)))
                {
                    Put(PropKind.StopSign, south.End, east.Start - 1);
                }
            }
        }

        PropKind[] curb = [PropKind.TrashCan, PropKind.OverflowingBin, PropKind.ParkingMeter, PropKind.ParkingMeter, PropKind.ParkingMeter, PropKind.StreetTree, PropKind.StreetTree, PropKind.Bollard, PropKind.BikeRack, PropKind.Hydrant, PropKind.NewsBox, PropKind.TrashBags, PropKind.GarbagePile, PropKind.Litter, PropKind.Litter];
        PropKind[] inner = [PropKind.NewsBox, PropKind.VendingMachine, PropKind.PhoneBooth, PropKind.Atm, PropKind.HotdogCart, PropKind.SandwichBoard, PropKind.TrashBags, PropKind.OverflowingBin, PropKind.Litter, PropKind.GarbagePile, PropKind.StreetPlanter];
        foreach (Street street in map.Streets)
        {
            int length = street.AlongX ? Width : Height;
            List<Street> crossings = [.. map.Streets.Where(other => other.AlongX != street.AlongX)];
            bool Crossing(int along)
                => crossings.Any(other => along >= other.Start - 1 && along <= other.End);

            for (int along = 4; along < length - 3; along += 12)
            {
                if (!Crossing(along))
                {
                    PutAt(PropKind.StreetLight, street.AlongX, along, along / 12 % 2 == 0 ? street.Start : street.End - 1);
                }
            }

            foreach (bool near in new[] { true, false })
            {
                for (int along = 5 + random.Next(3); along < length - 3; along += 3 + random.Next(4))
                {
                    if (!Crossing(along) && map.Playable.Contains(street.AlongX ? new GridCell(along, street.Start) : new GridCell(street.Start, along)))
                    {
                        PutAt(curb[random.Next(curb.Length)], street.AlongX, along, near ? street.Road - 1 : street.Road + street.Asphalt);
                    }
                }

                for (int along = 6 + random.Next(6); along < length - 3; along += 6 + random.Next(6))
                {
                    if (!Crossing(along) && map.Playable.Contains(street.AlongX ? new GridCell(along, street.Start) : new GridCell(street.Start, along)))
                    {
                        PutAt(inner[random.Next(inner.Length)], street.AlongX, along, near ? street.Start : street.End - 1);
                    }
                }
            }
        }

        Site square = map.AllOf(SiteKind.TownSquare).First();
        (int sx, int sy) = (square.Origin.X, square.Origin.Y);
        Put(PropKind.Fountain, sx + 12, sy + 6);
        Put(PropKind.Soapbox, sx + 18, sy + 13);
        Put(PropKind.NewsStand, sx + 24, sy + 16);
        Put(PropKind.Statue, sx + 4, sy + 11);
        Put(PropKind.Obelisk, sx + 23, sy + 12);
        foreach ((int dx, int dy) in new[] { (9, 5), (18, 5), (9, 11), (18, 11), (3, 13), (24, 10), (12, 3), (15, 3) })
        {
            Put(PropKind.Bench, sx + dx, sy + dy);
        }

        foreach ((int dx, int dy) in new[] { (3, 3), (6, 5), (21, 3), (24, 5), (5, 2), (22, 5) })
        {
            Put(PropKind.TreeOak, sx + dx, sy + dy);
        }

        foreach (Site park in map.AllOf(SiteKind.Park))
        {
            foreach ((int dx, int dy) in new[] { (1, 1), (11, 2), (20, 2), (26, 3), (2, 12), (10, 16), (22, 14), (27, 12), (17, 18), (6, 17) })
            {
                Put(random.Next(2) == 0 ? PropKind.TreeOak : PropKind.TreeMaple, park.Origin.X + dx, park.Origin.Y + dy);
            }

            foreach ((int dx, int dy) in new[] { (12, 5), (17, 5), (12, 11), (17, 11), (5, 13) })
            {
                Put(PropKind.Bench, park.Origin.X + dx, park.Origin.Y + dy);
            }
        }

        foreach ((int dx, int dy) in new[] { (2, 14), (24, 14) })
        {
            Put(PropKind.SubwayEntrance, sx + dx, sy + dy);
        }

        PropKind[] back = [PropKind.Dumpster, PropKind.TrashBags, PropKind.GarbagePile, PropKind.OverflowingBin, PropKind.Crates, PropKind.Pallets, PropKind.Cardboard, PropKind.Litter, PropKind.Barrel, PropKind.TrashBags, PropKind.Dumpster];
        for (int bj = firstInner; bj <= lastInner; bj++)
        {
            for (int bi = firstInner; bi <= lastInner; bi++)
            {
                int x = (acrossPeriod * bi) + boulevard;
                int y = (downPeriod * bj) + crossStreet;
                for (int along = x + 1; along < x + blockWidth - 2; along += 2 + random.Next(3))
                {
                    if (random.Next(10) < 7 && map.GroundAt(new GridCell(along, y + rowDepth + 3)) == Ground.Sidewalk)
                    {
                        Put(back[random.Next(back.Length)], along, y + rowDepth + 3 - random.Next(2));
                    }
                }
            }
        }

        foreach (Site cemetery in map.AllOf(SiteKind.Cemetery))
        {
            foreach ((int dx, int dy) in new[] { (1, 2), (7, 2), (1, 7), (7, 7), (2, 11), (7, 11) })
            {
                Put(PropKind.TreeDead, cemetery.Origin.X + dx, cemetery.Origin.Y + dy);
            }
        }

        for (int y = map.Playable.Y; y < map.Playable.Y + map.Playable.Height; y += 2)
        {
            for (int x = map.Playable.X; x < map.Playable.X + map.Playable.Width; x += 2)
            {
                if (map.Streets.Any(street => (street.AlongX ? y : x) >= street.Start && (street.AlongX ? y : x) < street.End))
                {
                    continue;
                }

                GridCell cell = new(x + random.Next(2), y + random.Next(2));
                PropKind[]? kinds = map.GroundAt(cell) switch
                {
                    Ground.Lawn => random.Next(5) < 2 ? [PropKind.TreeOak, PropKind.TreeBirch, PropKind.TreeMaple, PropKind.Bush, PropKind.BushRound, PropKind.Flowers, PropKind.FlowersRed, PropKind.FlowersBlue] : null,
                    Ground.Concrete => random.Next(7) == 0 ? [PropKind.Dumpster, PropKind.Planter, PropKind.Bollard, PropKind.TrashCan, PropKind.Crates, PropKind.Pallets] : null,
                    _ => null,
                };
                if (kinds is not null)
                {
                    Put(kinds[random.Next(kinds.Length)], cell.X, cell.Y);
                }
            }
        }

        void PutAt(PropKind kind, bool alongX, int along, int across)
            => Put(kind, alongX ? along : across, alongX ? across : along);

        bool Put(PropKind kind, int x, int y, int look = 0)
        {
            List<GridCell> cells = [.. Area(x, y, kind.Width, kind.Depth)];
            if (cells.Any(cell => !map.Has(cell) || taken.Contains(cell) || Road(map.GroundAt(cell)) || map.GroundAt(cell) is Ground.Water or Ground.Aisle || (map.GroundAt(cell) == Ground.Parking && kind != PropKind.ParkedInStall) || map.SiteAt(cell) is { Type.Outdoor: false }))
            {
                return false;
            }

            if (kind == PropKind.ParkedInStall && cells.Any(cell => map.GroundAt(cell) != Ground.Parking))
            {
                return false;
            }

            taken.UnionWith(cells);
            map.Add(new Prop(kind, new GridCell(x, y), look));
            return true;
        }
    }

    private bool Road(Ground ground)
        => ground is Ground.Asphalt or Ground.YellowSouth or Ground.YellowEast or Ground.DashSouth or Ground.DashEast or Ground.CrossingX or Ground.CrossingY;

    private IEnumerable<GridCell> Area(int x, int y, int w, int h)
        => from dy in Enumerable.Range(0, h) from dx in Enumerable.Range(0, w) select new GridCell(x + dx, y + dy);
}

/// <summary>
/// What goes into one district of the city.
/// </summary>
internal sealed record DistrictPlan
{
    /// <summary>Gets the name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the kind of place that is the district's heart.</summary>
    public required SiteKind Seat { get; init; }

    /// <summary>Gets who holds the district when the cult arrives.</summary>
    public required Hold Held { get; init; }

    /// <summary>Gets the places that take a whole block to themselves.</summary>
    public required IReadOnlyList<SiteKind> Features { get; init; }

    /// <summary>Gets the places that must stand there, in the order they are set down.</summary>
    public required IReadOnlyList<SiteKind> Required { get; init; }

    /// <summary>Gets what else fills the blocks.</summary>
    public required IReadOnlyList<SiteKind> Filler { get; init; }
}
