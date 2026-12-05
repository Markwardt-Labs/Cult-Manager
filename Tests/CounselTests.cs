namespace Markwardt.CultManager;

internal sealed class CounselTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private ICounsel counsel = null!;
    private IGameClock clock = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        counsel = rig.Get<ICounsel>();
        clock = rig.Get<IGameClock>();
        clock.Speed = 1;
    }

    [Test]
    public void ANewGameIsToldToBegThenToHurryTime()
    {
        counsel.Now.ShouldNotBeNull().ShouldContain("Press Beg");

        rig.Get<IDuties>().Assign(rig.State.Prophet, DutyKind.Beg);

        counsel.Now.ShouldNotBeNull().ShouldContain("press 2 or 3");
        clock.Speed = clock.Fastest;
        counsel.Now.ShouldBeNull();
    }

    [Test]
    public void AnOrderThatCannotBePaidForSaysToEarn()
    {
        rig.Cult.ReputationLevel = 2;
        Person drifter = rig.State.People.First(person => person.Role == Role.Drifter);
        drifter.Known = true;
        drifter.Confidence = 100;
        rig.Cult.Money = 5;
        rig.Get<IDuties>().Assign(rig.State.Prophet, DutyKind.Rite, drifter.Id).ShouldBeNull();
        rig.Cult.Money = 0;

        counsel.Now.ShouldNotBeNull().ShouldContain("Press Beg");
    }

    [Test]
    public void IdleFollowersAreSpokenOfWhileTheProphetIsBusy()
    {
        rig.Cult.ReputationLevel = 3;
        rig.Cult.SanctumLevel = 1;
        rig.Get<IFlock>().Join(rig.State.People.First(person => person.Role == Role.Drifter));
        rig.Get<IDuties>().Assign(rig.State.Prophet, DutyKind.Beg);

        counsel.Now.ShouldNotBeNull().ShouldStartWith("A follower has nothing to do");
    }

    [Test]
    public void NothingIsSaidWithHintsTurnedOff()
    {
        IPreferenceStore preferences = rig.Get<IPreferenceStore>();
        preferences.Change(preferences.Current with { Hints = false });

        counsel.Now.ShouldBeNull();
    }

    [Test]
    public void NothingIsSaidPastTheEarlyStages()
    {
        rig.Cult.ReputationLevel = 7;

        counsel.Now.ShouldBeNull();
    }
}
