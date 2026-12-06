namespace Markwardt.CultManager;

internal sealed class WarinessTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void AWatchfulTownIsSlowerToTrustAndASleepyOneQuicker()
    {
        int Won(Wariness wariness)
        {
            GameRig rig = new();
            rig.State.Wariness = wariness;
            Person drifter = rig.State.People.First(person => person.Role == Role.Drifter);
            drifter.Known = true;
            return rig.Get<IRecruiting>().Warm(drifter, 20);
        }

        int ordinary = Won(Wariness.Ordinary);

        Won(Wariness.Sleepy).ShouldBeGreaterThan(ordinary);
        Won(Wariness.Watchful).ShouldBeLessThan(ordinary);
    }

    [Test]
    public void AWatchfulTownNoticesMoreOfACrime()
    {
        GameRig rig = new();
        rig.State.Wariness = Wariness.Watchful;
        Mission mission = new() { Kind = MissionKind.BankJob, Site = rig.Session.Town.First(SiteKind.Bank).Id };

        rig.Get<IMissionOutcomes>().Apply(mission, true);

        rig.Cult.Heat.ShouldBe(42);
        rig.Get<IMissionCatalog>().Get(MissionKind.BankJob).Notice(rig.State.Wariness).ShouldBe($"Draws 42{Icon.Heat.Glyph}, twice that if it fails.");
    }

    [Test]
    public async Task TheChoiceIsSavedWithTheGame()
    {
        GameRig rig = new();
        rig.Session.New(5, wariness: Wariness.Sleepy);
        ISaveStore saves = rig.Get<ISaveStore>();

        await saves.Write(rig.State);

        GameState? read = await saves.Read();
        read.ShouldNotBeNull().Wariness.ShouldBe(Wariness.Sleepy);
        read.Summary.ShouldEndWith("sleepy town");
    }
}
