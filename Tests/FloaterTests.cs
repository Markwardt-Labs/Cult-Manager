namespace Markwardt.CultManager;

internal sealed class FloaterTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private List<Floater> floated = null!;
    private Person drifter = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        floated = [];
        rig.Get<ISignals>().Floated += floated.Add;
        drifter = rig.State.People.First(person => person.Role == Role.Drifter);
        drifter.Known = true;
    }

    [Test]
    public void TrustWonRisesFromWhoeverGaveIt()
    {
        Apply(MissionKind.GiftMeal, [0], drifter.Id);

        floated.ShouldContain(floater => floater.Over == drifter && floater.Words == $"+{(int)Math.Round(drifter.Confidence)} trust");
    }

    [Test]
    public void MoneyBroughtInRisesFromWhoeverWentForIt()
    {
        Apply(MissionKind.Beg, [0], -1);

        floated.ShouldContain(floater => floater.Over.IsProphet && floater.Words == $"+${rig.Cult.Money}" && floater.Tone == Tone.Good);
    }

    [Test]
    public void AStandingDutyStaysQuiet()
    {
        rig.Get<IMissionOutcomes>().Apply(new Mission { Id = 1, Kind = MissionKind.Beg, Site = 0, Members = [0], Standing = true }, true);

        floated.ShouldBeEmpty();
    }

    [Test]
    public void JoiningAndArrestAreSaid()
    {
        rig.Get<IFlock>().Join(drifter);
        rig.Get<IFlock>().Jail(drifter, 1);

        floated.Select(floater => floater.Words).ShouldBe(["Joined!", "Arrested"]);
    }

    private void Apply(MissionKind kind, List<int> members, int target)
        => rig.Get<IMissionOutcomes>().Apply(new Mission { Id = 1, Kind = kind, Site = target < 0 ? 0 : -1, Target = target, Members = members }, true);
}
