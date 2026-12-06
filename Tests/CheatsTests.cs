namespace Markwardt.CultManager;

/// <summary>
/// Tests for the shortcuts of cheat mode.
/// </summary>
internal sealed class CheatsTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private ICheats cheats = null!;
    private IPreferenceStore preferences = null!;

    /// <summary>
    /// Sets up a new game with cheat mode off.
    /// </summary>
    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        cheats = rig.Get<ICheats>();
        preferences = rig.Get<IPreferenceStore>();
        preferences.Change(preferences.Current with { Cheats = false });
    }

    /// <summary>
    /// Nothing happens while cheat mode is off.
    /// </summary>
    [Test]
    public void NothingWorksWhileTheModeIsOff()
    {
        cheats.Refusal(Cheat.Funds).ShouldNotBeNull();
        cheats.Use(Cheat.Funds);
        rig.Cult.Funds.ShouldBe(0);
    }

    /// <summary>
    /// With the mode on, the resource shortcuts add at once and heat goes.
    /// </summary>
    [Test]
    public void ResourcesAreAddedAtOnce()
    {
        preferences.Change(preferences.Current with { Cheats = true });
        rig.Cult.Heat = 40;
        cheats.Use(Cheat.Funds);
        cheats.Use(Cheat.Supplies);
        cheats.Use(Cheat.Pamphlets);
        cheats.Use(Cheat.Essence);
        cheats.Use(Cheat.Heat);
        rig.Cult.Funds.ShouldBeGreaterThanOrEqualTo(100000);
        rig.Cult.Supplies.ShouldBeGreaterThan(0);
        rig.Cult.Pamphlets.ShouldBeGreaterThan(0);
        rig.Cult.Essence.ShouldBeGreaterThan(0);
        rig.Cult.Heat.ShouldBe(0);
    }

    /// <summary>
    /// A level can be skipped, and taking the town and then the city climbs every level up to each.
    /// </summary>
    [Test]
    public void LevelsAreSkippedAndThePlaceTaken()
    {
        preferences.Change(preferences.Current with { Cheats = true });
        cheats.Use(Cheat.Level);
        rig.Cult.ReputationLevel.ShouldBe(2);
        cheats.Use(Cheat.Conquer);
        rig.Cult.ReputationLevel.ShouldBe(13);
        rig.State.Finished.ShouldBeFalse();
        cheats.Use(Cheat.Conquer);
        rig.State.Finished.ShouldBeTrue();
        cheats.Refusal(Cheat.Level).ShouldNotBeNull();
    }

    /// <summary>
    /// Recruiting stops at the room there is, and loyalty goes to the top.
    /// </summary>
    [Test]
    public void RecruitsFitTheRoomAndLoyaltyIsFull()
    {
        preferences.Change(preferences.Current with { Cheats = true });
        cheats.Use(Cheat.Recruit);
        IFlock flock = rig.Get<IFlock>();
        flock.Count.ShouldBeGreaterThan(0);
        flock.Count.ShouldBeLessThanOrEqualTo(flock.Capacity);
        rig.State.Followers.First().Loyalty = 10;
        cheats.Use(Cheat.Loyalty);
        rig.State.Followers.ShouldAllBe(person => person.Loyalty == 100);
        for (int i = 0; i < 6 && cheats.Refusal(Cheat.Recruit) is null; i++)
        {
            cheats.Use(Cheat.Recruit);
        }

        flock.Count.ShouldBeLessThanOrEqualTo(flock.Capacity);
    }

    /// <summary>
    /// Finding out everything works only in the city.
    /// </summary>
    [Test]
    public void EverythingIsFoundOutInTheCity()
    {
        preferences.Change(preferences.Current with { Cheats = true });
        cheats.Refusal(Cheat.Reveal).ShouldNotBeNull();
        rig.Cult.ReputationLevel = 13;
        rig.Cult.SanctumLevel = 3;
        rig.Get<ITravel>().Go(Destination.City);
        cheats.Use(Cheat.Reveal);
        rig.State.Conquest.OrderKnown.ShouldBeTrue();
        rig.State.Conquest.Rivals.ShouldAllBe(rival => rival.Known && rival.HomeKnown);
    }
}
