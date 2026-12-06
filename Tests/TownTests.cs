namespace Markwardt.CultManager;

internal sealed class TownTests(Node testScene) : TestClass(testScene)
{
    private readonly TownPlanner planner = new(new SiteCatalog());

    [Test]
    public void SitesLieInsideTheTownAndApart()
    {
        TownMap town = planner.Plan(1);

        HashSet<GridCell> taken = [];
        foreach (Site site in town.Sites)
        {
            for (int y = 0; y < site.Type.Depth; y++)
            {
                for (int x = 0; x < site.Type.Width; x++)
                {
                    GridCell cell = site.Origin.Offset(x, y);
                    town.Has(cell).ShouldBeTrue(site.Name);
                    taken.Add(cell).ShouldBeTrue($"{site.Name} overlaps at {cell}");
                    town.GroundAt(cell).ShouldNotBe(Ground.Asphalt, site.Name);
                }
            }
        }
    }

    [Test]
    public void TheMarketHasBaysOnTheSquareThatNobodyWalksThrough()
    {
        foreach (int seed in new[] { 1, 2, 3, 4 })
        {
            TownMap town = planner.Plan(seed);
            Site square = town.First(SiteKind.TownSquare);

            town.Pitches.Count.ShouldBeGreaterThan(2, $"seed {seed}: {town.Pitches.Count}");
            foreach (GridRegion pitch in town.Pitches)
            {
                town.Walkable(new GridCell(pitch.X, pitch.Y)).ShouldBeFalse();
                town.GroundAt(new GridCell(pitch.X, pitch.Y)).ShouldBe(Ground.Plaza);
                town.SiteAt(new GridCell(pitch.X, pitch.Y)).ShouldBe(square);
            }
        }
    }

    [Test]
    public void EveryLookOfEveryPropHasAPicture()
    {
        foreach (PropKind kind in Enum.GetValues<PropKind>().Where(kind => !kind.Parked && kind is not (PropKind.BillboardCult or PropKind.RitualCircle or PropKind.Soapbox)))
        {
            for (int look = 0; look < kind.Looks; look++)
            {
                ResourceLoader.Exists($"res://Assets/Props/{kind}{(look == 0 ? string.Empty : $"{look + 1}")}.png").ShouldBeTrue($"{kind} look {look}");
            }
        }
    }

    [Test]
    public void EveryLotYardAndDrivewayMeetsARoad()
    {
        foreach (int seed in new[] { 1, 2, 3 })
        {
            TownMap town = planner.Plan(seed);
            bool Paved(GridCell cell)
                => town.Has(cell) && town.GroundAt(cell) is Ground.Aisle or Ground.Parking or Ground.Concrete;
            bool Road(GridCell cell)
                => town.Has(cell) && town.GroundAt(cell) is Ground.Asphalt or Ground.YellowSouth or Ground.YellowEast or Ground.DashSouth or Ground.DashEast;
            GridCell[] steps = [new(1, 0), new(-1, 0), new(0, 1), new(0, -1)];
            HashSet<GridCell> seen = [];
            int lots = 0;
            for (int y = 0; y < town.Height; y++)
            {
                for (int x = 0; x < town.Width; x++)
                {
                    GridCell start = new(x, y);
                    if (!Paved(start) || town.SiteAt(start) is not null || !seen.Add(start))
                    {
                        continue;
                    }

                    List<GridCell> lot = [start];
                    for (int next = 0; next < lot.Count; next++)
                    {
                        foreach (GridCell step in steps)
                        {
                            GridCell cell = lot[next].Offset(step.X, step.Y);
                            if (Paved(cell) && seen.Add(cell))
                            {
                                lot.Add(cell);
                            }
                        }
                    }

                    lots++;
                    lot.Any(cell => steps.Any(step => Road(cell.Offset(step.X, step.Y)))).ShouldBeTrue($"the paving at {start} meets no road (seed {seed})");
                }
            }

            lots.ShouldBeGreaterThan(10);
        }
    }

    [Test]
    public void EveryBusinessHasAStallLotNearItsDoorThatMeetsARoad()
    {
        SiteKind[] businesses =
        [
            SiteKind.RadioStation, SiteKind.Church, SiteKind.Nightclub, SiteKind.Apartments, SiteKind.Motel, SiteKind.Convenience, SiteKind.PawnShop, SiteKind.Hardware,
            SiteKind.Diner, SiteKind.Laundromat, SiteKind.Bar, SiteKind.TownHall, SiteKind.FireStation, SiteKind.PoliceStation, SiteKind.GasStation, SiteKind.AutoShop,
            SiteKind.Bank, SiteKind.Supermarket, SiteKind.PrintShop, SiteKind.Library, SiteKind.PostOffice, SiteKind.Newspaper, SiteKind.Clinic, SiteKind.School,
            SiteKind.Warehouse, SiteKind.Headquarters, SiteKind.Factory, SiteKind.Cafe, SiteKind.Cinema, SiteKind.BurgerBar, SiteKind.Gym,
        ];
        foreach (int seed in new[] { 1, 2, 3 })
        {
            TownMap town = planner.Plan(seed);
            bool Paved(GridCell cell)
                => town.Has(cell) && town.GroundAt(cell) is Ground.Aisle or Ground.Parking or Ground.Concrete;
            bool Road(GridCell cell)
                => town.Has(cell) && town.GroundAt(cell) is Ground.Asphalt or Ground.YellowSouth or Ground.YellowEast or Ground.DashSouth or Ground.DashEast;
            GridCell[] steps = [new(1, 0), new(-1, 0), new(0, 1), new(0, -1)];
            foreach (Site site in town.Sites.Where(site => businesses.Contains(site.Kind)))
            {
                List<GridCell> stalls = [.. Enumerable.Range(site.Entrance.Y - 16, 33).SelectMany(y => Enumerable.Range(site.Entrance.X - 16, 33).Select(x => new GridCell(x, y))).Where(cell => town.Has(cell) && town.GroundAt(cell) == Ground.Parking)];
                stalls.ShouldNotBeEmpty($"{site.Name} has no stalls near its door (seed {seed})");
                HashSet<GridCell> seen = [.. stalls];
                Queue<GridCell> queue = new(stalls);
                bool reached = false;
                while (queue.TryDequeue(out GridCell cell) && !reached)
                {
                    foreach (GridCell step in steps)
                    {
                        GridCell next = cell.Offset(step.X, step.Y);
                        reached |= Road(next);
                        if (Paved(next) && seen.Add(next))
                        {
                            queue.Enqueue(next);
                        }
                    }
                }

                reached.ShouldBeTrue($"the stalls by {site.Name} do not meet a road (seed {seed})");
            }

            foreach (Site site in town.Sites)
            {
                bool paintsStalls = Enumerable.Range(site.Origin.Y, site.Type.Depth).SelectMany(y => Enumerable.Range(site.Origin.X, site.Type.Width).Select(x => new GridCell(x, y))).Any(cell => town.GroundAt(cell) == Ground.Parking);
                paintsStalls.ShouldBeFalse($"{site.Name} stands on stalls (seed {seed})");
            }
        }
    }

    [Test]
    public void BillboardsStandWellApartFromTheBuildings()
    {
        TownMap town = planner.Plan(1);
        foreach (Site board in town.AllOf(SiteKind.Billboard))
        {
            foreach (Site other in town.Sites.Where(site => site.Kind != SiteKind.Billboard))
            {
                int across = Math.Max(0, Math.Max(board.Origin.X - (other.Origin.X + other.Type.Width - 1), other.Origin.X - (board.Origin.X + board.Type.Width - 1)));
                int down = Math.Max(0, Math.Max(board.Origin.Y - (other.Origin.Y + other.Type.Depth - 1), other.Origin.Y - (board.Origin.Y + board.Type.Depth - 1)));
                Math.Max(across, down).ShouldBeGreaterThanOrEqualTo(5, $"the billboard at {board.Origin} is too near {other.Name}");
            }
        }
    }

    [Test]
    public void EveryHomeHasADrivewayToARoadAndAGarageKeepsItsCarInside()
    {
        foreach (int seed in new[] { 1, 2, 3 })
        {
            TownMap town = planner.Plan(seed);
            bool Paved(GridCell cell)
                => town.Has(cell) && town.SiteAt(cell) is null && town.GroundAt(cell) is Ground.Aisle or Ground.Parking or Ground.Concrete;
            bool Road(GridCell cell)
                => town.Has(cell) && town.GroundAt(cell) is Ground.Asphalt or Ground.YellowSouth or Ground.YellowEast or Ground.DashSouth or Ground.DashEast;
            GridCell[] steps = [new(1, 0), new(-1, 0), new(0, 1), new(0, -1)];
            HashSet<GridCell> open = [];
            Queue<GridCell> queue = [];
            for (int y = 0; y < town.Height; y++)
            {
                for (int x = 0; x < town.Width; x++)
                {
                    GridCell cell = new(x, y);
                    if (Paved(cell) && steps.Any(step => Road(cell.Offset(step.X, step.Y))) && open.Add(cell))
                    {
                        queue.Enqueue(cell);
                    }
                }
            }

            while (queue.TryDequeue(out GridCell cell))
            {
                foreach (GridCell step in steps)
                {
                    GridCell next = cell.Offset(step.X, step.Y);
                    if (Paved(next) && open.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            bool Near(Site site, GridCell cell, int reach)
                => cell.X >= site.Origin.X - reach && cell.X < site.Origin.X + site.Type.Width + reach && cell.Y >= site.Origin.Y - reach && cell.Y < site.Origin.Y + site.Type.Depth + reach;

            List<string> without = [.. town.Sites.Where(site => site.Type.Residents > 0 && !open.Any(cell => Near(site, cell, 2))).Select(site => $"{site.Name} {site.Kind} {site.Origin}")];
            without.ShouldBeEmpty($"homes without a driveway to a road (seed {seed})");

            foreach (Site garaged in town.AllOf(SiteKind.House4))
            {
                town.Props.Any(prop => prop.Kind == PropKind.ParkedAlongY && Near(garaged, prop.Cell, 2)).ShouldBeFalse($"{garaged.Name} has a car outside its garage (seed {seed})");
            }
        }
    }

    [Test]
    public void EveryHomeHasABinBesideItWithRoomToStandAtIt()
    {
        foreach (int seed in new[] { 1, 2, 3 })
        {
            TownMap town = planner.Plan(seed);
            foreach (Site home in town.Sites.Where(site => site.Type.Residents > 0))
            {
                int Gap(GridCell at)
                    => Math.Max(0, Math.Max(home.Origin.X - at.X, at.X - (home.Origin.X + home.Type.Width - 1))) + Math.Max(0, Math.Max(home.Origin.Y - at.Y, at.Y - (home.Origin.Y + home.Type.Depth - 1)));

                town.Props.Any(prop => prop.Kind is PropKind.TrashCan or PropKind.Dumpster && Gap(prop.Cell) <= 3 && (town.Walkable(prop.Cell.Offset(0, prop.Kind.Depth)) || town.Walkable(prop.Cell.Offset(prop.Kind.Width, 0)))).ShouldBeTrue($"{home.Name} has no bin (seed {seed})");
            }
        }
    }

    [Test]
    public void EveryUpgradeHasAPlotOfItsOwnOnTheCultsLandThatNobodyWalksOn()
    {
        TownMap town = planner.Plan(1);
        Site sanctum = town.First(SiteKind.Headquarters);

        town.Annexes.Select(annex => annex.Upgrade).ShouldBe(Enum.GetValues<Upgrade>(), ignoreOrder: true);
        HashSet<GridCell> taken = [];
        foreach (Annex annex in town.Annexes)
        {
            foreach (GridCell cell in Enumerable.Range(0, annex.Width * annex.Depth).Select(index => annex.Origin.Offset(index % annex.Width, index / annex.Width)))
            {
                town.Has(cell).ShouldBeTrue(annex.Upgrade.ToString());
                taken.Add(cell).ShouldBeTrue($"{annex.Upgrade} overlaps at {cell}");
                town.SiteAt(cell).ShouldBeNull(annex.Upgrade.ToString());
                town.Walkable(cell).ShouldBeFalse(annex.Upgrade.ToString());
                town.Props.Any(prop => prop.Cell == cell).ShouldBeFalse($"{annex.Upgrade} has a prop at {cell}");
            }
        }

        town.Walkable(sanctum.Entrance).ShouldBeTrue();
    }

    [Test]
    public void EveryPublicWorkHasOpenGroundBesideItsPlaceThatShutsOnceBuilt()
    {
        foreach (int seed in new[] { 1, 2, 3 })
        {
            TownMap town = planner.Plan(seed);
            town.Works.Select(plot => plot.Work).ShouldBe(Enum.GetValues<PublicWork>(), ignoreOrder: true);
            HashSet<GridCell> taken = [];
            foreach (WorkPlot plot in town.Works)
            {
                Site place = town.First(plot.Work.Site);
                Math.Abs(plot.Origin.X - place.Entrance.X).ShouldBeLessThan(24, plot.Work.ToString());
                foreach (GridCell cell in Enumerable.Range(0, plot.Width * plot.Depth).Select(index => plot.Origin.Offset(index % plot.Width, index / plot.Width)))
                {
                    town.Walkable(cell).ShouldBeTrue($"{plot.Work} seed {seed} at {cell}");
                    taken.Add(cell).ShouldBeTrue($"{plot.Work} overlaps at {cell}");
                    town.Props.Any(prop => prop.Cell == cell).ShouldBeFalse($"{plot.Work} has a prop at {cell}");
                }

                town.Wall(plot.Region);
                town.Walkable(plot.Origin).ShouldBeFalse(plot.Work.ToString());
            }
        }
    }

    [Test]
    public void EveryParkedCarStandsOnPavingThatMeetsARoad()
    {
        TownMap town = planner.Plan(1);
        List<Prop> cars = [.. town.Props.Where(prop => prop.Kind is PropKind.ParkedAlongY or PropKind.ParkedInStall)];
        cars.ShouldNotBeEmpty();
        cars.ShouldAllBe(car => town.GroundAt(car.Cell) == Ground.Concrete || town.GroundAt(car.Cell) == Ground.Parking || town.GroundAt(car.Cell) == Ground.Aisle);
    }

    [Test]
    public void EveryDoorCanBeReachedFromTheSanctum()
    {
        TownMap town = planner.Plan(1);
        PathFinder paths = new();
        GridCell sanctum = town.First(SiteKind.Headquarters).Entrance;

        foreach (Site site in town.Sites.Where(site => site.Kind != SiteKind.Headquarters))
        {
            town.Walkable(site.Entrance).ShouldBeTrue(site.Name);
            IReadOnlyList<GridCell> path = paths.Find(town, sanctum, site.Entrance);
            // A single step to a far place is the fallback for no route at all.
            path.Count.ShouldBeGreaterThan(1, site.Name);
            path[^1].ShouldBe(site.Entrance);
        }
    }

    [Test]
    public void WhatStandsIsSolidAndNoOpenGroundIsCutOff()
    {
        foreach (int seed in new[] { 1, 2, 1234 })
        {
            TownMap town = planner.Plan(seed);
            List<GridCell> open = [.. Enumerable.Range(0, town.Width * town.Height).Select(index => new GridCell(index % town.Width, index / town.Width)).Where(town.Walkable)];
            HashSet<GridCell> reached = [open[0]];
            Queue<GridCell> next = new(reached);
            while (next.TryDequeue(out GridCell here))
            {
                foreach (GridCell beside in new[] { here.Offset(1, 0), here.Offset(-1, 0), here.Offset(0, 1), here.Offset(0, -1) })
                {
                    if (town.Walkable(beside) && reached.Add(beside))
                    {
                        next.Enqueue(beside);
                    }
                }
            }

            reached.Count.ShouldBe(open.Count, $"seed {seed}");
            town.Sites.Where(site => !town.Walkable(site.Entrance)).Select(site => site.Name).ShouldBeEmpty($"seed {seed}");
            town.Props.Where(prop => prop.Kind.Solid && town.Walkable(prop.Cell)).ShouldBeEmpty($"seed {seed}");
        }
    }

    [Test]
    public void NobodyStandsInOrWalksThroughAnythingSolid()
    {
        GameRig rig = new();
        for (int moment = 0; moment < 144; moment++)
        {
            rig.Run(10);

            Inside(rig, rig.State.People.Where(person => !person.Gone).Select(person => person.Position)).ShouldBeEmpty($"after {rig.State.Minutes} minutes");
        }
    }

    [Test]
    public void FightersGoRoundWhatStandsInTheWay()
    {
        GameRig rig = new();
        IBattlefield battlefield = rig.Get<IBattlefield>();
        foreach (SiteKind kind in new[] { SiteKind.Supermarket, SiteKind.TownSquare, SiteKind.Warehouse, SiteKind.Cemetery })
        {
            battlefield.Start(0, rig.Session.Town.First(kind).Id, [0], 6, 2);
            // The cult's one fighter is put well away, behind the place, so that the police have to find a way to them.
            Fighter lone = battlefield.Current!.Fighters[0];
            lone.Position = rig.Session.Town.Nearest(rig.Session.Town.First(kind).Origin.Center + new Vector2(-4, -4));
            lone.Health = lone.MaxHealth = 100000;
            lone.Stunned = 100000;
            for (int step = 0; step < 600 && battlefield.Current is not null; step++)
            {
                battlefield.Update(0.1);

                Inside(rig, battlefield.Current?.Fighters.Select(fighter => fighter.Position) ?? []).ShouldBeEmpty($"{kind}, step {step}");
            }

            battlefield.Current!.Fighters.Where(fighter => fighter.Police).ShouldAllBe(fighter => fighter.Position.DistanceTo(lone.Position) < 4, kind.ToString());
            rig.State.Skirmishes.Clear();
        }
    }

    [Test]
    public void WhoeverASaveLeftInsideSomethingStepsOutOfIt()
    {
        GameRig rig = new();
        Person person = rig.State.People[1];
        person.Position = rig.Session.Town.Props.First(prop => prop.Kind == PropKind.VendingMachine).Cell.Center;

        rig.Session.Restore(rig.State);

        rig.Session.Town.Walkable(GridCell.At(person.Position)).ShouldBeTrue();
    }

    [Test]
    public void EveryKindOfSiteIsBuilt()
    {
        TownMap town = planner.Plan(1);

        foreach (SiteKind kind in Enum.GetValues<SiteKind>())
        {
            town.AllOf(kind).ShouldNotBeEmpty(kind.ToString());
        }
    }

    [Test]
    public void SameSeedPlansTheSameTown()
        => planner.Plan(5).Props.ShouldBe(planner.Plan(5).Props);

    [Test]
    public void EverybodyHasAHomeAndTheProphetIsFirst()
    {
        TownMap town = planner.Plan(3);

        List<Person> people = new PopulationBuilder().Populate(town, 3);

        people[0].IsProphet.ShouldBeTrue();
        people.Select(person => person.Id).ShouldBe(Enumerable.Range(0, people.Count));
        people.Select(person => person.Name).ShouldBeUnique();
        people.Where(person => person.Home < 0).ShouldAllBe(person => person.Role == Role.Drifter);
        people.Count(person => person.Role == Role.Officer).ShouldBe(18);
        List<Person> coupled = [.. people.Where(person => person.Spouse >= 0)];
        coupled.Count.ShouldBeGreaterThan(people.Count / 3);
        coupled.ShouldAllBe(person => people[person.Spouse].Spouse == person.Id && people[person.Spouse].Home == person.Home && person.Spouse != person.Id);
        coupled.ShouldAllBe(person => person.Role != Role.Student && person.Role != Role.Drifter);
        // No home takes more than it sleeps, nor more couples than it has double beds.
        town.Sites.Where(site => people.Count(person => person.Home == site.Id && !person.IsProphet) > site.Type.Residents).ShouldBeEmpty();
        town.Sites.Where(site => coupled.Count(person => person.Home == site.Id) > site.Type.Doubles * 2).ShouldBeEmpty();
    }

    // Those somewhere solid. A bench is solid but sat on.
    private IEnumerable<Vector2> Inside(GameRig rig, IEnumerable<Vector2> positions)
    {
        TownMap town = rig.Session.Town;
        return positions.Where(position => !town.Walkable(GridCell.At(position)) && !town.Props.Any(prop => prop.Kind == PropKind.Bench && prop.Cell == GridCell.At(position)));
    }
}
