namespace Markwardt.CultManager;

/// <summary>
/// Tests for the account of what comes in and goes out in a day.
/// </summary>
internal sealed class SupplyTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IDuties duties = null!;
    private ISupply supply = null!;

    /// <summary>
    /// Sets up a game at nine on the first morning.
    /// </summary>
    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        duties = rig.Get<IDuties>();
        supply = rig.Get<ISupply>();
        rig.Cult.ReputationLevel = 5;
        rig.Cult.SanctumLevel = 0;
        rig.State.Minutes = 9 * 60;
        rig.State.NextHappening = 1e12;
    }

    /// <summary>
    /// What is said to come in a day is what the duty brings over the sixteen hours its worker is up.
    /// </summary>
    [Test]
    public void ADayOfADutyIsWhatItsHoursBring()
    {
        rig.Cult.Funds = 0;
        duties.Assign(rig.State.Prophet, DutyKind.Beg).ShouldBeNull();

        double daily = supply.Flows().Single(flow => flow.Source == rig.Get<IDutyCatalog>().Get(DutyKind.Beg).Name).Daily;
        rig.Run(6 * 60);

        ((double)rig.Cult.Funds).ShouldBe(daily * 6 / 16, 1.5);
    }

    /// <summary>
    /// A duty that is held up brings and takes nothing, so it is left out.
    /// </summary>
    [Test]
    public void ADutyThatIsHeldUpIsNotCounted()
    {
        Person subject = rig.State.People.First(person => person.Role == Role.Drifter);
        subject.Known = true;
        rig.Cult.Funds = 20;
        duties.Assign(rig.State.Prophet, DutyKind.Befriend, subject.Id, Approach.Coffee).ShouldBeNull();
        supply.Flows().ShouldContain(flow => flow.Commodity == Commodity.Funds && flow.Daily < 0 && flow.Source.EndsWith("for prospects", StringComparison.Ordinal));

        rig.Cult.Funds = 0;
        rig.Run(120);

        duties.Waiting(rig.State.Prophet).ShouldNotBeNull();
        supply.Flows().ShouldNotContain(flow => flow.Source.EndsWith("for prospects", StringComparison.Ordinal));
    }
}
