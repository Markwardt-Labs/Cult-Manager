namespace Markwardt.CultManager;

internal sealed class CounselTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private ICounsel counsel = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        counsel = rig.Get<ICounsel>();
    }

    [Test]
    public void ANewGameIsToldToBegAndThenNothing()
    {
        counsel.Now.ShouldNotBeNull().About.ShouldContain("Search the Trash, below, to build reputation");

        rig.Get<IDuties>().Assign(rig.State.Prophet, DutyKind.Beg);

        counsel.Now.ShouldBeNull();
    }

    [Test]
    public void AnOrderThatCannotBePaidForSaysToEarn()
    {
        rig.Cult.ReputationLevel = 2;
        Person drifter = rig.State.People.First(person => person.Role == Role.Drifter);
        drifter.Known = true;
        drifter.Confidence = 100;
        rig.Cult.Funds = 5;
        rig.Get<IDuties>().Assign(rig.State.Prophet, DutyKind.Rite, drifter.Id).ShouldBeNull();
        rig.Cult.Funds = 0;

        counsel.Now.ShouldNotBeNull().Words.ShouldBe($"No {Icon.Funds.Glyph} for this");
    }

    [Test]
    public void IdleFollowersAreSpokenOfWhileTheProphetIsBusy()
    {
        rig.Cult.ReputationLevel = 3;
        rig.Cult.SanctumLevel = 1;
        rig.Get<IFlock>().Join(rig.State.People.First(person => person.Role == Role.Drifter));
        rig.Get<IDuties>().Assign(rig.State.Prophet, DutyKind.Beg);

        counsel.Now.ShouldNotBeNull().Words.ShouldBe("A follower is idle");
    }

    [Test]
    public void LongBeggingAtTheFirstLevelIsToldItEarnsNoReputation()
    {
        Person prophet = rig.State.Prophet;
        rig.Get<IDuties>().Assign(prophet, DutyKind.Beg);
        prophet.Labor.Worked = 200;

        counsel.Now.ShouldNotBeNull().Words.ShouldBe("Begging earns no reputation");
    }

    [Test]
    public void IdleFollowersAreSpokenOfEvenWhenTheProphetIsIdleToo()
    {
        rig.Cult.ReputationLevel = 3;
        rig.Cult.SanctumLevel = 1;
        rig.Get<IFlock>().Join(rig.State.People.First(person => person.Role == Role.Drifter));
        foreach (Person person in rig.State.People.Where(person => !person.IsProphet && !person.IsFollower))
        {
            person.Gone = true;
        }

        counsel.Now.ShouldNotBeNull().Words.ShouldBe("A follower is idle");
    }

    [Test]
    public void ANamedProspectIsPointedToWhenNothingElseIsIdle()
    {
        rig.Cult.ReputationLevel = 2;
        Person drifter = rig.State.People.First(person => person.Role == Role.Drifter);
        drifter.Known = true;
        drifter.Susceptibility = 1.5;
        drifter.Confidence = 30;

        counsel.Now.ShouldNotBeNull().Words.ShouldBe($"{drifter.Name} will hear you");
    }

    [Test]
    public void SomebodyWhoWouldJoinWithNoRoomIsToldSo()
    {
        rig.Cult.ReputationLevel = 3;
        rig.Cult.SanctumLevel = 0;
        rig.Get<IFlock>().Join(rig.State.People.First(person => person.Role == Role.Drifter));
        Person waiting = rig.State.People.First(person => person.Role == Role.Retiree && !person.IsFollower);
        waiting.Known = true;
        waiting.Susceptibility = 1.5;
        waiting.Confidence = 100;

        counsel.Now.ShouldNotBeNull().Words.ShouldBe($"{waiting.Name} would join, but there is no room");
    }

    [Test]
    public void TheBestWayOfFindingPeopleIsNamedWhenNobodyKnownWillListen()
    {
        rig.Cult.ReputationLevel = 3;
        Person professional = rig.State.People.First(person => person.Tier == 2);
        professional.Known = true;

        counsel.Now.ShouldNotBeNull().About.ShouldContain("Stake Out");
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
