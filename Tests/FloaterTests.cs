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
    public void TrustWonRisesFromWhoeverIsBeingWonNowAndThen()
    {
        rig.Cult.ReputationLevel = 2;
        Person prophet = rig.State.Prophet;
        rig.Get<IDuties>().Assign(prophet, DutyKind.Befriend, drifter.Id);
        rig.Meet(prophet, drifter);

        rig.Get<IDutyWork>().Update(60);

        floated.ShouldContain(floater => floater.Over == drifter && floater.Words.EndsWith(" trust"));
    }

    [Test]
    public void FundsBroughtInRisesFromWhoeverWentForIt()
    {
        Apply(MissionKind.Smuggling, [0]);

        string gained = $"+{rig.Cult.Funds:N0}{Icon.Funds.Glyph}";
        floated.ShouldContain(floater => floater.Over.IsProphet && floater.Words == gained && floater.Tone == Tone.Good);
    }

    [Test]
    public void JoiningAndArrestAreSaid()
    {
        rig.Get<IFlock>().Join(drifter);
        rig.Get<IFlock>().Jail(drifter, 1);

        floated.Select(floater => floater.Words).ShouldBe(["Joined!", "Arrested"]);
    }

    private void Apply(MissionKind kind, List<int> members)
        => rig.Get<IMissionOutcomes>().Apply(new Mission { Id = 1, Kind = kind, Site = 0, Members = members }, true);
}
