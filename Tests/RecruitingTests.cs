namespace Markwardt.CultManager;

internal sealed class RecruitingTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IRecruiting recruiting = null!;
    private Person drifter = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        recruiting = rig.Get<IRecruiting>();
        drifter = rig.State.People.First(person => person.Role == Role.Drifter);
        (drifter.Susceptibility, drifter.Known) = (1, true);
    }

    [Test]
    public void AStrangerGivesNoTrust()
    {
        drifter.Known = false;

        recruiting.Warm(drifter, 500).ShouldBe(0);

        drifter.Confidence.ShouldBe(0);
    }

    [Test]
    public void SmallTalkOnlyGoesSoFar()
    {
        recruiting.Warm(drifter, 500, recruiting.SmallTalk);

        drifter.Confidence.ShouldBe(recruiting.SmallTalk);
    }

    [Test]
    public void ImportantPeopleWillNotTakeANobodySeriously()
    {
        Person mayor = rig.State.People.First(person => person.Role == Role.Mayor);
        mayor.Known = true;

        recruiting.Warm(mayor, 1000);

        recruiting.Reluctance(mayor).ShouldNotBeNull();
        mayor.Confidence.ShouldBe(30);
        recruiting.Reluctance(drifter).ShouldBeNull();
    }

    [Test]
    public void OnlyReputationDecidesWhoListens()
    {
        Person banker = rig.State.People.First(person => person.Role == Role.Banker);

        rig.Cult.SanctumLevel = 6;
        recruiting.Reluctance(banker).ShouldNotBeNull();
        rig.Cult.SanctumLevel = 0;
        rig.Cult.ReputationLevel = 7;
        recruiting.Reluctance(banker).ShouldBeNull();
    }

    [Test]
    public void ImportantPeopleAreHarderToWin()
    {
        rig.Cult.ReputationLevel = 7;
        Person banker = rig.State.People.First(person => person.Role == Role.Banker);
        (banker.Susceptibility, banker.Known) = (1, true);

        recruiting.Warm(banker, 20);
        recruiting.Warm(drifter, 20);

        banker.Confidence.ShouldBeLessThan(drifter.Confidence);
    }

    [Test]
    public void ARiteNeedsTrust()
    {
        drifter.Confidence = recruiting.Trust - 1;

        recruiting.Wash(drifter, 100).ShouldBe(0);

        drifter.IsFollower.ShouldBeFalse();
    }

    [Test]
    public void TheBrainwashedJoin()
    {
        drifter.Confidence = recruiting.Trust;

        recruiting.Wash(drifter, 40);
        drifter.IsFollower.ShouldBeFalse();
        recruiting.Wash(drifter, 100);

        drifter.IsFollower.ShouldBeTrue();
    }

    [Test]
    public void NobodyJoinsWithoutARoomForThem()
    {
        rig.Get<IFlock>().Join(rig.State.People.Last(person => person.Role == Role.Retiree));
        drifter.Confidence = recruiting.Trust;

        recruiting.Wash(drifter, 500);

        drifter.IsFollower.ShouldBeFalse();
        drifter.Brainwash.ShouldBe(99);
    }

    [Test]
    public void NeglectCoolsTrust()
    {
        drifter.Confidence = 50;
        drifter.Brainwash = 20;

        recruiting.Fade();

        drifter.Confidence.ShouldBe(47);
        drifter.Brainwash.ShouldBe(18);
    }

    [Test]
    public void CompleteTrustHoldsThroughNeglect()
    {
        drifter.Confidence = recruiting.Trust;

        recruiting.Fade();

        drifter.Confidence.ShouldBe(recruiting.Trust);
    }

    [Test]
    public void NothingFadesUnderSomebodyBeingWorkedOn()
    {
        drifter.Confidence = 70;
        rig.State.Prophet.Doing = DutyKind.Befriend;
        rig.State.Prophet.Subject = drifter.Id;

        recruiting.Fade();

        drifter.Confidence.ShouldBe(70);
    }

    [Test]
    public void TrustDoesNotFadeUnderAGuest()
    {
        drifter.Confidence = 70;
        rig.State.Missions.Add(new Mission { Id = 1, Kind = MissionKind.Vigil, Members = [0], Guests = [drifter.Id] });

        recruiting.Fade();

        drifter.Confidence.ShouldBe(70);
    }
}
