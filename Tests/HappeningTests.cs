namespace Markwardt.CultManager;

internal sealed class HappeningTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void NothingHappensToANewcomer()
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = 2;

        for (int day = 0; day < 5; day++)
        {
            rig.State.Minutes = (day * 1440) + (12 * 60);
            rig.Get<IHappenings>().Hour(12);
        }

        rig.State.Happening.ShouldBeNull();
        rig.State.NextHappening.ShouldBe(0);
    }

    [Test]
    public void SomethingIsDueWithinADayAndThenWaitsForAnAnswer()
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = 3;
        int arose = 0;
        rig.Get<IHappenings>().Arose += () => arose++;

        rig.Run(60);
        (rig.State.NextHappening - rig.State.Minutes).ShouldBeInRange(8 * 60, 20 * 60);
        rig.State.NextHappening = rig.State.Minutes + 30;
        rig.Run(3 * 60);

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
                GameRig rig = Entangled();
                rig.Cult.Funds = 1000000;
                IHappenings happenings = rig.Get<IHappenings>();
                happenings.Raise(kind).ShouldBeTrue(kind.ToString());
                happenings.Story.ShouldNotContain("{");
                int written = rig.News.Count;

                happenings.Choose(choice);

                happenings.Waiting.ShouldBeNull();
                rig.News.Count.ShouldBeGreaterThan(written);
                rig.Cult.Funds.ShouldBeGreaterThanOrEqualTo(0);
                rig.Cult.Supplies.ShouldBeGreaterThanOrEqualTo(0);
            }
        }
    }

    [Test]
    public void ThereIsAlwaysAnAnswerThatCostsNothing()
    {
        new GameRig().Get<IHappeningCatalog>().All.ShouldAllBe(happening => happening.Choices.Any(choice => choice.Funds == 0 && choice.Supplies == 0));
        new GameRig().Get<IHappeningCatalog>().All.Select(happening => happening.Kind).ShouldBe(Enum.GetValues<HappeningKind>());
    }

    [Test]
    public void ACostlyAnswerIsRefusedToThoseWhoCannotPayAndChargedToThoseWhoCan()
    {
        GameRig rig = Settled();
        IHappenings happenings = rig.Get<IHappenings>();
        happenings.Raise(HappeningKind.Storm);
        rig.Cult.Funds = 100;

        happenings.Refusal(1).ShouldNotBeNull();
        happenings.Choose(1);
        happenings.Waiting.ShouldNotBeNull();

        rig.Cult.Funds = 20000;
        happenings.Choose(1);
        rig.Cult.Funds.ShouldBe(8000);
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
        Directory.Delete(rig.Get<SaveOptions>().Folder, true);
    }

    [Test]
    public void TheSameThingDoesNotComeTwiceRunning()
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = 3;
        IHappenings happenings = rig.Get<IHappenings>();
        List<HappeningKind> seen = [];
        happenings.Arose += () => seen.Add(rig.State.Happening!.Kind);

        for (int turn = 0; turn < 60 && seen.Count < 20; turn++)
        {
            rig.State.NextHappening = 1;
            happenings.Hour(12);
            rig.State.Happening = null;
        }

        seen.Count.ShouldBe(20);
        seen.Zip(seen.Skip(1)).ShouldAllBe(pair => pair.First != pair.Second);
    }

    [Test]
    public void LeavingTheTransmitterSilentTakesTheCampaignOffTheAir()
    {
        GameRig rig = Settled();
        IHappenings happenings = rig.Get<IHappenings>();
        happenings.Raise(HappeningKind.Transmitter);

        happenings.Choose(2);

        rig.Cult.Campaign.ShouldBe(Campaign.None);
    }

    [Test]
    public void ThingsGoOnHappeningOnceTheTownIsWon()
    {
        GameRig rig = Settled();
        rig.Cult.ReputationLevel = 12;
        rig.State.Finished = true;
        rig.State.NextHappening = 1;

        rig.Get<IHappenings>().Hour(12);

        rig.State.Happening.ShouldNotBeNull();
    }

    [Test]
    public void NothingIsAskedAboutWhatTheCultDoesNotHave()
    {
        GameRig rig = new();
        IHappenings happenings = rig.Get<IHappenings>();

        happenings.Raise(HappeningKind.PatronsDue).ShouldBeFalse();
        happenings.Raise(HappeningKind.PaintedSign).ShouldBeFalse();
        happenings.Raise(HappeningKind.FieldWork).ShouldBeFalse();
        happenings.Raise(HappeningKind.Birthday).ShouldBeFalse();
    }

    [Test]
    public void FieldWorkPaysByTheFreeHand()
    {
        GameRig rig = Settled();
        IHappenings happenings = rig.Get<IHappenings>();
        rig.State.Followers.First().JailedUntil = rig.State.Minutes + 600;
        happenings.Raise(HappeningKind.FieldWork);

        happenings.Choose(0);

        rig.Cult.Funds.ShouldBe(500 + (3 * 10 * 100));
    }

    [Test]
    public void NoAnswerToATheftLeavesTheCultRicher()
    {
        foreach (HappeningKind kind in new[] { HappeningKind.BreakIn, HappeningKind.LightTin })
        {
            for (int choice = 0; choice < 3; choice++)
            {
                GameRig rig = Settled();
                IHappenings happenings = rig.Get<IHappenings>();
                rig.Cult.Funds = 50000;
                happenings.Raise(kind).ShouldBeTrue();

                happenings.Choose(choice);

                rig.Cult.Funds.ShouldBeLessThanOrEqualTo(50000);
            }
        }
    }

    [Test]
    public void KeepingAFoundWalletIsHeardAsCoin()
    {
        GameRig rig = Settled();
        IHappenings happenings = rig.Get<IHappenings>();
        List<Cue> heard = [];
        rig.Get<ISignals>().Cued += heard.Add;
        happenings.Raise(HappeningKind.LostWallet).ShouldBeTrue();

        happenings.Choose(0);

        heard.ShouldContain(Cue.Coin);
        rig.Cult.Count(Counter.Happenings).ShouldBe(1);
    }

    [Test]
    public void NobodyBreaksInOnAnEmptyStrongbox()
    {
        GameRig rig = Settled();
        rig.Cult.Funds = 10;

        rig.Get<IHappenings>().Raise(HappeningKind.BreakIn).ShouldBeFalse();
    }

    // A cult far enough along for any of them: with followers, and enough to pay for any answer.
    private GameRig Settled()
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = 12;
        rig.Cult.SanctumLevel = 5;
        rig.Cult.Funds = 500;
        rig.Cult.Supplies = 20;
        rig.Cult.Heat = 40;
        rig.Cult.Patron = Patron.HollowKing;
        rig.Cult.Campaign = Campaign.Hope;
        rig.State.People[^1].Gone = true;
        rig.Cult.Billboards.Add(rig.Session.Town.First(SiteKind.Billboard).Id);
        rig.Cult.Tally(Counter.PoliceFightsWon);
        foreach (Person person in rig.State.People.Where(person => person.Role == Role.Drifter || person.Role == Role.Student).Take(4))
        {
            rig.Get<IFlock>().Join(person);
        }

        return rig;
    }

    // The same, with somebody begging, somebody in a cell, a marriage into the cult and one within it.
    private GameRig Entangled()
    {
        GameRig rig = Settled();
        Person[] followers = [.. rig.State.Followers];
        followers[0].Doing = DutyKind.Beg;
        followers[1].JailedUntil = rig.State.Minutes + 1440;
        // One follower married outside the flock, and a couple who are both in it.
        Person[] married = [.. rig.State.People.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone && person.Owns < 0 && person.Spouse >= 0)];
        rig.Get<IFlock>().Join(married[0]);
        Person wed = married.First(person => person.Id != married[0].Id && person.Spouse != married[0].Id && rig.State.People[person.Spouse].Owns < 0);
        rig.Get<IFlock>().Join(wed);
        rig.Get<IFlock>().Join(rig.State.People[wed.Spouse]);
        rig.State.People.First(person => person.Role == Role.Retiree && !person.IsFollower).Known = true;
        return rig;
    }

    [Test]
    public void NoSergeantLiesHurtWhereNobodyHasFoughtThePolice()
    {
        GameRig rig = Settled();
        rig.Cult.Counters.Clear();

        rig.Get<IHappenings>().Raise(HappeningKind.HurtSergeant).ShouldBeFalse();
    }

    [Test]
    public void ACellLetterOnlyComesFromSomebodyInside()
    {
        GameRig rig = Entangled();
        foreach (Person person in rig.State.People)
        {
            person.JailedUntil = 0;
        }

        rig.Get<IHappenings>().Raise(HappeningKind.CellLetter).ShouldBeFalse();
    }
}
