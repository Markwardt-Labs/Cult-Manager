namespace Markwardt.CultManager;

internal sealed class LedgerTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void TheNightlyAccountsAreNotSpokenOfEarly()
        => new GameRig().Get<ILedger>().Funds.ShouldBe("Funds");

    [Test]
    public void FundsSayWhatMidnightWillBring()
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = 5;
        rig.Cult.SanctumLevel = 2;
        Accounts accounts = rig.Get<IDailyRound>().Forecast();

        string words = rig.Get<ILedger>().Funds;

        words.ShouldContain($"Rent and upkeep  -{accounts.Upkeep.Figure}");
        words.ShouldContain($"In all  -{accounts.Upkeep.Figure}");
        words.ShouldContain("cannot be met");
        words.ShouldNotContain("Protection");

        rig.Cult.Funds = 1000;
        rig.Get<ILedger>().Funds.ShouldNotContain("cannot be met");
    }

    [Test]
    public void SuppliesSayHowLongTheyWillLast()
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = 5;
        rig.Get<ILedger>().Supplies.ShouldContain("Too few");
        foreach (Person person in rig.State.People.Skip(1).Take(10).ToList())
        {
            rig.Get<IFlock>().Join(person);
        }

        rig.Cult.Supplies = 7;
        rig.Get<ILedger>().Supplies.ShouldContain("Enough for 3 nights.");

        rig.Cult.Supplies = 1;
        rig.Get<ILedger>().Supplies.ShouldContain("Not enough for tonight.");

        rig.Cult.Upgrades.Add(Upgrade.Pantry);
        rig.Get<ILedger>().Supplies.ShouldContain($"4{Icon.Supplies.Glyph} arrive each night.");
        rig.Get<ILedger>().Supplies.ShouldNotContain("Enough for");
    }

    [Test]
    public void HeatSaysHowFastItFades()
    {
        GameRig rig = new();

        rig.Get<ILedger>().Heat.ShouldContain($"Fades by {rig.Get<IDailyRound>().Forecast().Cooling:0}{Icon.Heat.Glyph} each night.");
    }
}
