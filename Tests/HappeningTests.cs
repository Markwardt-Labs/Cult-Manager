namespace Markwardt.CultManager;

internal sealed class HappeningTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void NothingHappensToANewcomer()
    {
        GameRig rig = new();
        rig.Cult.Stage = 5;

        rig.Run(5 * 1440);

        rig.State.Happening.ShouldBeNull();
        rig.State.NextHappening.ShouldBe(0);
    }

    [Test]
    public void SomethingHappensWithinADayOrSoAndWaitsForAnAnswer()
    {
        GameRig rig = new();
        rig.Cult.Stage = 7;
        int arose = 0;
        rig.Get<IHappenings>().Arose += () => arose++;

        rig.Run(2 * 1440);

        arose.ShouldBe(1);
        rig.Get<IHappenings>().Waiting.ShouldNotBeNull();
        rig.Get<IHappenings>().Story.ShouldNotContain("{");
    }

    [Test]
    public void EveryAnswerToEveryHappeningCanBeCarriedOut()
    {
        foreach (HappeningKind kind in Enum.GetValues<HappeningKind>())
        {
            int choices = new GameRig().Get<IHappeningCatalog>().Get(kind).Choices.Count;
            for (int choice = 0; choice < choices; choice++)
            {
                GameRig rig = Settled();
                IHappenings happenings = rig.Get<IHappenings>();
                happenings.Raise(kind).ShouldBeTrue(kind.ToString());
                happenings.Story.ShouldNotContain("{");
                int written = rig.State.Journal.Count;

                happenings.Choose(choice);

                happenings.Waiting.ShouldBeNull();
                rig.State.Journal.Count.ShouldBeGreaterThan(written);
                rig.Cult.Money.ShouldBeGreaterThanOrEqualTo(0);
                rig.Cult.Supplies.ShouldBeGreaterThanOrEqualTo(0);
            }
        }
    }

    [Test]
    public void ThereIsAlwaysAnAnswerThatCostsNothing()
    {
        new GameRig().Get<IHappeningCatalog>().All.ShouldAllBe(happening => happening.Choices.Any(choice => choice.Money == 0 && choice.Supplies == 0));
        new GameRig().Get<IHappeningCatalog>().All.Select(happening => happening.Kind).ShouldBe(Enum.GetValues<HappeningKind>());
    }

    [Test]
    public void ACostlyAnswerIsRefusedToThoseWhoCannotPayAndChargedToThoseWhoCan()
    {
        GameRig rig = Settled();
        IHappenings happenings = rig.Get<IHappenings>();
        happenings.Raise(HappeningKind.Storm);
        rig.Cult.Money = 100;

        happenings.Refusal(1).ShouldNotBeNull();
        happenings.Choose(1);
        happenings.Waiting.ShouldNotBeNull();

        rig.Cult.Money = 200;
        happenings.Choose(1);
        rig.Cult.Money.ShouldBe(80);
        happenings.Waiting.ShouldBeNull();
    }

    [Test]
    public async Task WhatWaitsIsKeptInTheSavedGame()
    {
        GameRig rig = Settled();
        rig.Get<IHappenings>().Raise(HappeningKind.LostWallet);
        PendingHappening waiting = rig.State.Happening!;

        await rig.Get<ISaveStore>().Write(rig.State);
        GameState? read = await rig.Get<ISaveStore>().Read();

        read!.Happening.ShouldBe(waiting);
        read.RecentHappenings.ShouldBe([HappeningKind.LostWallet]);
        File.Delete(rig.Get<SaveOptions>().Path);
    }

    // A cult far enough along for any of them: with followers, and enough to pay for any answer.
    private GameRig Settled()
    {
        GameRig rig = new();
        rig.Cult.Stage = 22;
        rig.Cult.SanctumLevel = 4;
        rig.Cult.Money = 500;
        rig.Cult.Supplies = 20;
        foreach (Person person in rig.State.People.Where(person => person.Role == Role.Drifter || person.Role == Role.Student).Take(4))
        {
            rig.Get<IFlock>().Join(person);
        }

        return rig;
    }
}
