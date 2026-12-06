namespace Markwardt.CultManager;

internal sealed class SaveTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public async Task ASavedGameComesBackAsItWas()
    {
        GameRig rig = new();
        ISaveStore saves = rig.Get<ISaveStore>();
        rig.Cult.ReputationLevel = 3;
        rig.Cult.Reputation = 42;
        rig.Cult.Pamphlets = 20;
        rig.Cult.Funds = 321;
        rig.Cult.DarkLevel = 2;
        rig.State.People[3].Confidence = 55;
        rig.Cult.Tally(Counter.PamphletRuns);
        rig.Cult.Relics.Add(Relic.BlackCodex);
        rig.State.Missions.Add(new Mission { Id = 1, Kind = MissionKind.Meeting, Site = 0, Members = [0] });
        rig.State.Prophet.Mission = 1;

        await saves.Write(rig.State);
        GameState? read = await saves.Read();

        read.ShouldNotBeNull();
        read.Cult.ReputationLevel.ShouldBe(3);
        read.Cult.Reputation.ShouldBe(42);
        read.Cult.Funds.ShouldBe(321);
        read.Cult.Count(Counter.PamphletRuns).ShouldBe(1);
        read.Cult.DarkLevel.ShouldBe(2);
        read.People[3].Confidence.ShouldBe(55);
        read.Cult.Relics.ShouldContain(Relic.BlackCodex);
        read.Missions.Count.ShouldBe(1);
        read.People.Count.ShouldBe(rig.State.People.Count);
        File.Delete(rig.Get<SaveOptions>().Path);

        // The restored game must carry on and finish what was under way.
        rig.Session.Restore(read);
        rig.Run(900);
        rig.State.Missions.ShouldBeEmpty();
    }

    [Test]
    public async Task TheProphetsWalkGoesOnAfterALoad()
    {
        GameRig rig = new();
        rig.State.NextHappening = 1e12;
        ITownLife life = rig.Get<ITownLife>();
        Person prophet = rig.State.Prophet;
        Site far = rig.Session.Town.Sites.OrderByDescending(site => site.Entrance.Center.DistanceSquaredTo(prophet.Position)).First();
        life.Send(prophet, far.Id, Activity.Waiting);
        Vector2 end = prophet.Path.Last();

        await rig.Get<ISaveStore>().Write(rig.State);
        rig.Session.Restore((await rig.Get<ISaveStore>().Read())!);
        File.Delete(rig.Get<SaveOptions>().Path);
        prophet = rig.State.Prophet;
        life.Update(0.1);

        prophet.Path.Last().ShouldBe(end);
        prophet.Goal.ShouldBe(far.Id);
    }

    [Test]
    public void AMembersWalkToTheirPartGoesOnAfterALoad()
    {
        GameRig rig = new();
        rig.State.NextHappening = 1e12;
        Site park = rig.Session.Town.Base(0);
        Person prophet = rig.State.Prophet;
        rig.State.Missions.Add(new Mission { Id = 1, Kind = MissionKind.Rally, Site = park.Id, Members = [0], Phase = MissionPhase.Working });
        prophet.Mission = 1;
        // As a save leaves somebody who was shifting to their place.
        prophet.At = -1;
        prophet.Goal = -1;

        rig.Get<IMissionBoard>().Update(0.1);

        prophet.Goal.ShouldBe(park.Id);
    }

    [Test]
    public async Task AWalkLostToALoadIsNotLeftInTheStreetWhenTheRitesCannotGoOn()
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = 12;
        rig.Cult.SanctumLevel = 2;
        rig.Cult.Funds = 0;
        Person acolyte = rig.State.People[1];
        rig.Get<IFlock>().Join(acolyte);
        acolyte.Rank = Rank.Acolyte;
        Person subject = rig.State.People[2];
        subject.Known = true;
        subject.Confidence = 100;
        acolyte.Doing = DutyKind.Rite;
        acolyte.Subject = subject.Id;
        acolyte.At = -1;
        acolyte.Goal = -1;

        await rig.Get<ISaveStore>().Write(rig.State);
        rig.Session.Restore((await rig.Get<ISaveStore>().Read())!);
        File.Delete(rig.Get<SaveOptions>().Path);
        rig.Get<IDutyWork>().Update(0.1);

        rig.State.People[1].Goal.ShouldBe(rig.Session.Town.Base(rig.Cult.SanctumLevel).Id);
    }

    [Test]
    public void SomebodyWaitingForRoomIsToldOfOnceADayAcrossLoads()
    {
        GameRig rig = new();
        rig.Cult.FullNoticeDay = rig.State.Day;
        Person subject = rig.State.People.First(person => !person.IsProphet && rig.Get<IRecruiting>().Reluctance(person) is null);
        subject.Confidence = 100;
        subject.Brainwash = 99.9;
        foreach (Person person in rig.State.People.Where(person => !person.IsProphet && person != subject && person.Owns < 0).Take(rig.Get<IFlock>().Capacity))
        {
            person.IsFollower = true;
        }

        int lines = rig.News.Count;
        rig.Get<IRecruiting>().Wash(subject, 500);

        subject.Brainwash.ShouldBe(99);
        rig.News.Count.ShouldBe(lines);
    }

    [Test]
    public async Task AnUnreadableSaveFallsBackOnTheOneBeforeIt()
    {
        string path = Path.Combine(Path.GetTempPath(), $"cult-{Guid.NewGuid():N}.json");
        SaveStore saves = new(new SaveOptions { Path = path });
        GameRig rig = new();
        rig.Cult.Funds = 111;
        await saves.Write(rig.State);
        rig.Cult.Funds = 222;
        await saves.Write(rig.State);
        (await saves.Read())!.Cult.Funds.ShouldBe(222);

        await File.WriteAllTextAsync(path, "{ not json");
        GameState? read = await saves.Read();

        read.ShouldNotBeNull();
        read.Cult.Funds.ShouldBe(111);
        File.Delete(path);
        saves.Exists.ShouldBeTrue();
        File.Delete(path + ".bak");
        saves.Exists.ShouldBeFalse();
    }

    [Test]
    public async Task ABrokenSaveReadsAsNothing()
    {
        string path = Path.Combine(Path.GetTempPath(), $"cult-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, "{ not json");

        GameState? read = await new SaveStore(new SaveOptions { Path = path }).Read();

        read.ShouldBeNull();
        File.Delete(path);
    }
}
