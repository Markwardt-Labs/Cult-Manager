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
        Directory.Delete(rig.Get<SaveOptions>().Folder, true);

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
        Directory.Delete(rig.Get<SaveOptions>().Folder, true);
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
        Directory.Delete(rig.Get<SaveOptions>().Folder, true);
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
        string folder = Path.Combine(Path.GetTempPath(), $"cults-{Guid.NewGuid():N}");
        SaveStore saves = new(new SaveOptions { Folder = folder });
        GameRig rig = new();
        rig.Cult.Funds = 111;
        await saves.Write(rig.State);
        rig.Cult.Funds = 222;
        await saves.Write(rig.State);
        (await saves.Read())!.Cult.Funds.ShouldBe(222);

        string path = Path.Combine(folder, $"{rig.State.Id}.json");
        await File.WriteAllTextAsync(path, "{ not json");
        GameState? read = await saves.Read();

        read.ShouldNotBeNull();
        read.Cult.Funds.ShouldBe(111);
        File.Delete(path);
        saves.Exists.ShouldBeTrue();
        File.Delete(path + ".bak");
        saves.Exists.ShouldBeFalse();
        Directory.Delete(folder, true);
    }

    [Test]
    public async Task ABrokenSaveReadsAsNothing()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"cults-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "broken.json"), "{ not json");
        SaveStore saves = new(new SaveOptions { Folder = folder });

        (await saves.Read()).ShouldBeNull();
        (await saves.List()).ShouldHaveSingleItem().Readable.ShouldBeFalse();
        Directory.Delete(folder, true);
    }

    [Test]
    public async Task EachCultKeepsItsOwnSaveAndContinueResumesTheOneWrittenLast()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"cults-{Guid.NewGuid():N}");
        SaveStore saves = new(new SaveOptions { Folder = folder });
        GameRig first = new();
        GameRig second = new(seed: 5);
        first.Cult.Funds = 111;
        second.Cult.Funds = 222;
        first.State.Id.ShouldNotBe(second.State.Id);

        await saves.Write(first.State);
        await saves.Write(second.State);
        File.SetLastWriteTimeUtc(Path.Combine(folder, $"{first.State.Id}.json"), DateTime.UtcNow.AddMinutes(-5));

        IReadOnlyList<SavedGame> games = await saves.List();
        games.Select(game => game.Id).ShouldBe([second.State.Id, first.State.Id]);
        (await saves.Read())!.Cult.Funds.ShouldBe(222);
        (await saves.Open(first.State.Id))!.Cult.Funds.ShouldBe(111);

        await saves.Delete(second.State.Id);
        (await saves.List()).ShouldHaveSingleItem().Id.ShouldBe(first.State.Id);
        Directory.Delete(folder, true);
    }

    [Test]
    public async Task TheSingleSaveOfAnEarlierVersionJoinsTheOthers()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"cults-{Guid.NewGuid():N}");
        string old = Path.Combine(Path.GetTempPath(), $"cult-{Guid.NewGuid():N}.json");
        GameRig rig = new();
        rig.Cult.Funds = 333;
        rig.State.Id = string.Empty;
        SaveStore writer = new(new SaveOptions { Folder = Path.Combine(folder, "scratch") });
        await writer.Write(rig.State);
        File.Move(Directory.GetFiles(Path.Combine(folder, "scratch"), "*.json").Single(), old);

        SaveStore saves = new(new SaveOptions { Folder = folder, Legacy = old });

        File.Exists(old).ShouldBeFalse();
        (await saves.Read())!.Cult.Funds.ShouldBe(333);
        Directory.Delete(folder, true);
    }
}
