namespace Markwardt.CultManager;

internal sealed class SaveTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public async Task ASavedGameComesBackAsItWas()
    {
        GameRig rig = new();
        ISaveStore saves = rig.Get<ISaveStore>();
        rig.Cult.Stage = 7;
        rig.Cult.Pamphlets = 20;
        rig.Cult.Money = 321;
        rig.Cult.DarkLevel = 2;
        rig.State.People[3].Confidence = 55;
        rig.Cult.Tally(Counter.PamphletRuns);
        rig.Cult.Relics.Add(Relic.BlackCodex);
        rig.State.Missions.Add(new Mission { Id = 1, Kind = MissionKind.Meeting, Site = 0, Members = [0] });
        rig.State.Prophet.Mission = 1;

        await saves.Write(rig.State);
        GameState? read = await saves.Read();

        read.ShouldNotBeNull();
        read.Cult.Money.ShouldBe(321);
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
    public async Task ABrokenSaveReadsAsNothing()
    {
        string path = Path.Combine(Path.GetTempPath(), $"cult-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, "{ not json");

        GameState? read = await new SaveStore(new SaveOptions { Path = path }).Read();

        read.ShouldBeNull();
        File.Delete(path);
    }
}
