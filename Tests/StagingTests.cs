namespace Markwardt.CultManager;

internal sealed class StagingTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IDuties duties = null!;

    [Setup]
    public void Setup()
    {
        // Nine in the morning, in a downtown apartment, with nothing happening by chance.
        rig = new GameRig();
        duties = rig.Get<IDuties>();
        rig.Cult.ReputationLevel = 12;
        rig.Cult.SanctumLevel = 2;
        rig.Cult.Funds = 500;
        rig.Cult.Supplies = 100;
        rig.State.Minutes = 9 * 60;
        rig.State.NextHappening = 1e12;
    }

    [Test]
    public void BeggedFundsIsHandedOverBySomebodyWhoWalksUp()
    {
        Person prophet = rig.State.Prophet;
        Site square = rig.Session.Town.First(SiteKind.TownSquare);
        duties.Assign(prophet, DutyKind.Beg, post: square.Id);
        IEncounters encounters = rig.Get<IEncounters>();
        int paid = 0;
        int funds = rig.Cult.Funds;

        // By noon there are plenty with time to stop.
        rig.State.Minutes = 12 * 60;
        Tick(900, () =>
        {
            if (rig.Cult.Funds > funds)
            {
                paid++;
            }

            funds = rig.Cult.Funds;
            foreach (Visit visit in encounters.Visits.Where(visit => visit.Arrived && visit.Visitor.Partner == prophet.Id))
            {
                visit.Visitor.Position.DistanceTo(prophet.Position).ShouldBeLessThan(1.6f);
                visit.Visitor.Facing.ShouldBe((prophet.Position - visit.Visitor.Position).ToFacing());
                prophet.Facing.ShouldBe((visit.Visitor.Position - prophet.Position).ToFacing());
                prophet.Pose.ShouldBe(Pose.Offer);
            }

            return paid >= 2;
        });

        paid.ShouldBeGreaterThanOrEqualTo(2);
    }

    [Test]
    public void WorkDoneOutsideABuildingKeepsThemOutOfDoors()
    {
        Person follower = Follower();
        Site market = rig.Session.Town.First(SiteKind.Supermarket);
        duties.Assign(follower, DutyKind.Beg, post: market.Id);

        Tick(600, () => follower.At == market.Id && !follower.IsMoving && follower.Pose == Pose.Offer);

        rig.Get<ICrowds>().Visible(follower).ShouldBeTrue();
        rig.Get<IInteriors>().Containing(follower).ShouldBe(-1);
        rig.Session.Town.GroundAt(GridCell.At(follower.Position)).ShouldBe(Ground.Sidewalk);
    }

    [Test]
    public void TalkIsHadAtAPublicPlaceBothGoTo()
    {
        Person prophet = rig.State.Prophet;
        Person drifter = rig.State.People.First(person => person.Role == Role.Drifter);
        Site park = rig.Session.Town.First(SiteKind.Park);
        Vector2 grounds = rig.Get<ISpots>().Grounds(park);
        Stand(prophet, grounds + new Vector2(6, 0));
        Stand(drifter, grounds + new Vector2(-6, 0));
        drifter.Known = true;
        duties.Assign(prophet, DutyKind.Befriend, drifter.Id);

        Tick(600, () => prophet.Partner == drifter.Id);

        prophet.Partner.ShouldBe(drifter.Id);
        prophet.Pose.ShouldBe(Pose.Talk);
        drifter.Pose.ShouldBe(Pose.Talk);
        (prophet.At, drifter.At).ShouldBe((park.Id, park.Id));
        prophet.Position.DistanceTo(drifter.Position).ShouldBe(1f, 0.2f);
        prophet.Facing.ShouldBe((drifter.Position - prophet.Position).ToFacing());
        drifter.Facing.ShouldBe((prophet.Position - drifter.Position).ToFacing());

        duties.Stop(prophet);
        Tick(3, () => false);

        drifter.Engaged.ShouldBeFalse();

        void Stand(Person person, Vector2 spot)
        {
            person.Position = spot;
            person.Path.Clear();
            person.At = -1;
            person.Goal = -1;
        }
    }

    [Test]
    public void CoffeeIsTakenWhereItIsServedAtThatHour()
    {
        Person prophet = rig.State.Prophet;
        // Two who live by night, so are up at every hour tried here.
        prophet.Rises = 13 * 60;
        Person drifter = rig.State.People.First(person => person.Role == Role.Drifter && person.Rises >= 16 * 60);
        drifter.Known = true;
        rig.State.Minutes = (20 * 60) + 30;
        duties.Assign(prophet, DutyKind.Befriend, drifter.Id, Approach.Coffee).ShouldBeNull();
        IDutyWork work = rig.Get<IDutyWork>();

        Heading().ShouldBe(SiteKind.Diner);
        drifter.Engaged.ShouldBeTrue();
        rig.State.Minutes = 23 * 60;
        Heading().ShouldBe(SiteKind.Bar);
        rig.State.Minutes = 28 * 60;
        work.Update(1);
        // With nowhere to be seen at it, the work itself goes on.
        duties.Waiting(prophet).ShouldBeNull();
        drifter.Engaged.ShouldBeFalse();

        SiteKind Heading()
        {
            work.Update(1);
            drifter.Goal.ShouldBe(prophet.Goal);
            return rig.Session.Town.Sites[prophet.Goal].Kind;
        }
    }

    [Test]
    public void WorkOnPassersByIsDoneOnTheSidewalkOfAStreet()
    {
        Person prophet = rig.State.Prophet;
        TownMap town = rig.Session.Town;
        IDutyPosts posts = rig.Get<IDutyPosts>();

        foreach (DutyKind kind in new[] { DutyKind.Beg, DutyKind.Busk, DutyKind.Pamphlets, DutyKind.BakeSale })
        {
            foreach (Site site in rig.Get<IDutyRules>().Places(kind).Where(site => kind == DutyKind.Beg || !site.Type.Outdoor))
            {
                prophet.Labor = new();
                GridCell cell = GridCell.At(posts.Of(prophet, rig.Get<IDutyCatalog>().Get(kind), site).Position);

                town.GroundAt(cell).ShouldBe(Ground.Sidewalk, site.Name);
                // In view, not round the back of a building.
                town.SiteAt(cell.Offset(3, 3))?.Type.Outdoor.ShouldBeTrue(site.Name);
                rig.Get<ITownPlanner>().Streets.ShouldContain(street => (street.AlongX ? cell.Y : cell.X) >= street.Start && (street.AlongX ? cell.Y : cell.X) < street.End, site.Name);
            }
        }
    }

    [Test]
    public void SearchingTheTrashIsDoneBesideABinAndMovesToAnotherAfterAnHour()
    {
        Person prophet = rig.State.Prophet;
        IDutyPosts posts = rig.Get<IDutyPosts>();
        DutyDefinition dig = rig.Get<IDutyCatalog>().Get(DutyKind.Dig);
        int binned = 0;
        int moved = 0;

        foreach (Site site in rig.Get<IDutyRules>().Places(DutyKind.Dig))
        {
            prophet.Labor = new();
            GridCell first = GridCell.At(posts.Of(prophet, dig, site).Position);
            if (!Beside(first))
            {
                continue;
            }

            binned++;
            prophet.Labor.Worked = 59;
            GridCell.At(posts.Of(prophet, dig, site).Position).ShouldBe(first, site.Name);

            prophet.Labor.Worked = 60;
            GridCell second = GridCell.At(posts.Of(prophet, dig, site).Position);
            Beside(second).ShouldBeTrue(site.Name);
            moved += second == first ? 0 : 1;
        }

        binned.ShouldBeGreaterThan(0);
        moved.ShouldBeGreaterThan(0);

        bool Beside(GridCell cell)
            => rig.Session.Town.Props.Any(prop => dig.Beside.Contains(prop.Kind) && (prop.Cell.Offset(0, prop.Kind.Depth) == cell || prop.Cell.Offset(prop.Kind.Width, 0) == cell));
    }

    [Test]
    public void SearchingTheTrashAtAHomeIsDoneBesideItsOwnBin()
    {
        Person prophet = rig.State.Prophet;
        IDutyPosts posts = rig.Get<IDutyPosts>();
        DutyDefinition dig = rig.Get<IDutyCatalog>().Get(DutyKind.Dig);
        TownMap town = rig.Session.Town;
        int homes = 0;

        foreach (Site home in rig.Get<IDutyRules>().Places(DutyKind.Dig).Where(site => site.Type.Residents > 0))
        {
            prophet.Labor = new();
            GridCell cell = GridCell.At(posts.Of(prophet, dig, home).Position);
            int Gap(GridCell at)
                => Math.Max(0, Math.Max(home.Origin.X - at.X, at.X - (home.Origin.X + home.Type.Width - 1))) + Math.Max(0, Math.Max(home.Origin.Y - at.Y, at.Y - (home.Origin.Y + home.Type.Depth - 1)));

            town.Props.Any(prop => dig.Beside.Contains(prop.Kind) && Gap(prop.Cell) <= 3 && (prop.Cell.Offset(0, prop.Kind.Depth) == cell || prop.Cell.Offset(prop.Kind.Width, 0) == cell)).ShouldBeTrue(home.Name);
            homes++;
        }

        homes.ShouldBeGreaterThan(10);
    }

    [Test]
    public void ATeamBoundForSomewhereFarGoesTogetherAndWorksInALine()
    {
        rig.State.Minutes = 23 * 60;
        rig.State.Prophet.Position = rig.Session.Town.First(SiteKind.Park).Entrance.Center;
        Person[] hands = [Follower(), Follower(), Follower()];
        IMissionBoard board = rig.Get<IMissionBoard>();
        IMarches marches = rig.Get<IMarches>();
        Site warehouse = rig.Session.Town.First(SiteKind.Warehouse);
        List<Person> team = [rig.State.Prophet, .. hands];
        board.Launch(MissionKind.Smuggling, warehouse.Id, [.. team.Select(person => person.Id)]).ShouldBeNull();
        Mission mission = rig.State.Missions[0];
        int marched = 0;
        float widest = 0;

        Tick(1200, () =>
        {
            if (marches.Underway(mission.Id))
            {
                marched++;
                widest = Math.Max(widest, team.Where(person => person.Led).Max(person => person.Position.DistanceTo(rig.State.Prophet.Position)));
            }

            return mission.Phase == MissionPhase.Working && team.All(person => person.Pose == Pose.Work);
        });

        marched.ShouldBeGreaterThan(5);
        widest.ShouldBeLessThan(3f);
        team.ShouldAllBe(person => person.Facing == Facing.NorthEast && person.Outside);
        Apart(team);
    }

    [Test]
    public void AVigilInTheParkIsARingFacingItsMiddle()
    {
        rig.Cult.SanctumLevel = 0;
        rig.State.Minutes = 19 * 60;
        IRecruiting recruiting = rig.Get<IRecruiting>();
        List<Person> helpers = [Follower(), Follower(), Follower()];
        List<Person> trusting = [.. rig.State.People.Where(person => !person.IsProphet && !person.IsFollower && recruiting.Reluctance(person) is null).Take(4)];
        foreach (Person person in trusting)
        {
            (person.Known, person.Confidence, person.Activity) = (true, rig.Get<IRecruiting>().Trust, Activity.Waiting);
        }

        IMissionBoard board = rig.Get<IMissionBoard>();
        Site park = rig.Session.Town.Base(0);
        board.Launch(MissionKind.Vigil, park.Id, [0, .. helpers.Select(person => person.Id)]).ShouldBeNull();
        Mission vigil = rig.State.Missions[0];
        List<Person> all = [rig.State.Prophet, .. helpers, .. vigil.Guests.Select(id => rig.State.People[id])];

        Tick(1200, () => vigil.Phase == MissionPhase.Working && all.All(person => person.Pose != Pose.None));

        all.Count.ShouldBeGreaterThan(3);
        Vector2 middle = rig.Get<ISpots>().Grounds(park);
        all.ShouldAllBe(person => person.Facing == (middle - person.Position).ToFacing() && person.Position.DistanceTo(middle) < 3);
        rig.State.Prophet.Pose.ShouldBe(Pose.Cheer);
        all.Skip(1).ShouldAllBe(person => person.Pose == Pose.Pray);
        Apart(all);
    }

    [Test]
    public void ARallyCrowdStandsInRowsFacingTheSpeaker()
    {
        List<Person> team = [rig.State.Prophet, .. Enumerable.Range(0, 4).Select(_ => Follower())];
        IMissionBoard board = rig.Get<IMissionBoard>();
        Site square = rig.Session.Town.First(SiteKind.TownSquare);
        rig.Cult.Funds = 500000;
        // The town is up and about, not all still in bed.
        Tick(1, () => true);
        board.Launch(MissionKind.Rally, square.Id, [.. team.Select(person => person.Id)]).ShouldBeNull();
        Mission rally = rig.State.Missions[0];

        IReadOnlyDictionary<int, Station> parts = rig.Get<IMissionStaging>().Arrange(rally);

        Vector2 speaker = parts[0].Place.Position;
        rally.Guests.Count.ShouldBeGreaterThan(10);
        rally.Guests.ShouldAllBe(id => parts[id].Place.Position.X > speaker.X + 1 && parts[id].Place.Facing == (speaker - parts[id].Place.Position).ToFacing());
        parts.Values.ShouldAllBe(part => rig.Session.Town.Walkable(GridCell.At(part.Place.Position)));
        List<Vector2> stood = [.. parts.Values.Select(part => part.Place.Position)];
        stood.ShouldAllBe(one => stood.Count(other => other.DistanceTo(one) < 0.6f) == 1);
    }

    [Test]
    public void AFightBeginsWhereTheTeamHasGathered()
    {
        List<Person> team = [rig.State.Prophet, Follower(), Follower()];
        IMissionBoard board = rig.Get<IMissionBoard>();
        Site park = board.Targets(MissionKind.Ambush)[0];
        board.Launch(MissionKind.Ambush, park.Id, [.. team.Select(person => person.Id)]).ShouldBeNull();
        Mission ambush = rig.State.Missions[0];
        IReadOnlyDictionary<int, Station> parts = rig.Get<IMissionStaging>().Arrange(ambush);
        float furthest = 0;

        Tick(1200, () =>
        {
            if (ambush.Phase != MissionPhase.Fighting)
            {
                // Kept up to date until the moment before the fight takes them over.
                furthest = team.Max(person => person.Position.DistanceTo(parts[person.Id].Place.Position));
                return false;
            }

            return true;
        });

        ambush.Phase.ShouldBe(MissionPhase.Fighting);
        furthest.ShouldBeLessThan(2.5f);
    }

    private void Apart(IReadOnlyList<Person> people)
        => people.ShouldAllBe(one => people.Count(other => other.Position.DistanceTo(one.Position) < 0.6f) == 1);

    // Ticks the game at a brisk pace, looking after each one, until satisfied.
    private void Tick(int most, Func<bool> done)
    {
        ISimulation simulation = rig.Get<ISimulation>();
        IGameClock clock = rig.Get<IGameClock>();
        for (int tick = 0; tick < most; tick++)
        {
            clock.Speed = clock.Fast;
            simulation.Tick(0.1);
            if (done())
            {
                return;
            }
        }
    }

    private Person Follower()
    {
        Person person = rig.State.People.First(person => !person.IsFollower && person.Role is Role.Drifter or Role.Student);
        rig.Get<IFlock>().Join(person);
        return person;
    }
}
