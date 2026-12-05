namespace Markwardt.CultManager;

internal sealed class LedgerTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void TheNightlyAccountsAreNotSpokenOfEarly()
        => new GameRig().Get<ILedger>().Money.ShouldBe("Money");

    [Test]
    public void MoneySaysWhatMidnightWillBring()
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = 5;
        rig.Cult.SanctumLevel = 2;
        Accounts accounts = rig.Get<IDailyRound>().Forecast();

        string words = rig.Get<ILedger>().Money;

        words.ShouldContain($"Rent and upkeep  -${accounts.Upkeep}");
        words.ShouldContain($"In all  -${accounts.Upkeep}");
        words.ShouldContain("cannot be met");
        words.ShouldNotContain("Protection");

        rig.Cult.Money = 1000;
        rig.Get<ILedger>().Money.ShouldNotContain("cannot be met");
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
        rig.Get<ILedger>().Supplies.ShouldContain("4 arrive each night.");
        rig.Get<ILedger>().Supplies.ShouldNotContain("Enough for");
    }

    [Test]
    public void HeatSaysHowFastItFades()
    {
        GameRig rig = new();

        rig.Get<ILedger>().Heat.ShouldContain($"Fades by {rig.Get<IDailyRound>().Forecast().Cooling:0} each night.");
    }
}
