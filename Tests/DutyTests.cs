namespace Markwardt.CultManager;

internal sealed class DutyTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IDuties duties = null!;

    [Setup]
    public void Setup()
    {
        // Nine in the morning of the first day, with the duties panel just learned.
        rig = new GameRig();
        duties = rig.Get<IDuties>();
        rig.Cult.ReputationLevel = 5;
        rig.Cult.SanctumLevel = 2;
        rig.Cult.Funds = 200;
        rig.State.Minutes = 9 * 60;
        // Nothing happens by chance while a test watches the funds.
        rig.State.NextHappening = 1e12;
    }

    [Test]
    public void OnlyDutiesAlreadyLearnedAreOffered()
    {
        rig.Cult.ReputationLevel = 1;

        duties.Offered.ShouldBe([DutyKind.Beg, DutyKind.Dig]);
        duties.Assign(rig.State.Prophet, DutyKind.Shoplift).ShouldBe("Not yet learned.");
        rig.State.Prophet.Doing.ShouldBeNull();

        rig.Cult.ReputationLevel = 12;
        duties.Offered.ShouldContain(DutyKind.Shoplift);
        duties.Offered.ShouldNotContain(DutyKind.Befriend);
        duties.Offered.ShouldNotContain(DutyKind.Rite);
    }

    [Test]
    public void WhatWasLearnedLatestIsOfferedFirst()
    {
        rig.Cult.ReputationLevel = 3;

        duties.Offered.ShouldBe([DutyKind.StakeOut, DutyKind.OddJobs, DutyKind.Pamphlets, DutyKind.Print, DutyKind.DoorKnocking, DutyKind.Busk, DutyKind.Beg, DutyKind.Dig]);
    }

    [Test]
    public void ATreatThatRunsOutOfFundsIsReportedOnceForAWhile()
    {
        Person prophet = rig.State.Prophet;
        Person subject = rig.State.People.First(person => person.Role == Role.Drifter);
        subject.Known = true;
        rig.Cult.SanctumLevel = 0;
        rig.Cult.Funds = 20;
        duties.Assign(prophet, DutyKind.Befriend, subject.Id, Approach.Coffee).ShouldBeNull();
        rig.Cult.Funds = 0;

        rig.Run(60);
        // A few funds arrive and are soon gone.
        rig.Cult.Funds = 1;
        rig.Run(60);

        rig.News.Count(entry => entry.Text == $"The treats for {subject.Name} are held up. There are no {Icon.Funds.Glyph} for it.").ShouldBe(1);
    }

    [Test]
    public void ADayBringsItsFullTakeAndNothingIsDoneAsleep()
    {
        // The prophet is up from seven to eleven at night.
        Person prophet = rig.State.Prophet;
        rig.Cult.Funds = 0;
        duties.Assign(prophet, DutyKind.Beg).ShouldBeNull();
        IDutyRules rules = rig.Get<IDutyRules>();
        double day = rules.Yields(DutyKind.Beg, prophet)[Goods.Funds] * 24;
        duties.Hourly()[Goods.Funds].ShouldBe(day / 16, 0.001);

        Pass(7 * 60, 23 * 60);
        int atBed = rig.Cult.Funds;
        Pass(23 * 60, 31 * 60);

        ((double)atBed).ShouldBe(day, 1.5);
        rig.Cult.Funds.ShouldBe(atBed);
        prophet.Activity.ShouldBe(Activity.Sleeping);
        duties.Resting(prophet).ShouldBe("Asleep until 07:00.");

        Pass(31 * 60, 33 * 60);

        rig.Cult.Funds.ShouldBeGreaterThan(atBed);
        prophet.Activity.ShouldNotBe(Activity.Sleeping);
        duties.Resting(prophet).ShouldBeNull();
    }

    [Test]
    public void WhoeverSitsThroughRitesGoesHomeForTheNight()
    {
        Person drifter = Stranger();
        drifter.Known = true;
        drifter.Confidence = rig.Get<IRecruiting>().Trust;
        duties.Assign(rig.State.Prophet, DutyKind.Rite, drifter.Id).ShouldBeNull();
        rig.Run(60);
        drifter.Attending.ShouldBeTrue();
        double washed = drifter.Brainwash;

        Pass((23 * 60) + 30, (24 * 60) + 30);

        drifter.Attending.ShouldBeFalse();
        drifter.Brainwash.ShouldBe(washed);
    }

    [Test]
    public void ADutyBringsItsRateFromTheMomentItIsGivenWhateverIsSeen()
    {
        // Barely up: shops shut, streets empty and nobody arrived anywhere.
        rig.Cult.ReputationLevel = 6;
        rig.State.Minutes = 7 * 60;
        rig.Cult.Funds = 0;
        Person prophet = rig.State.Prophet;
        duties.Assign(prophet, DutyKind.Shoplift).ShouldBeNull();
        double rate = rig.Get<IDutyRules>().Yields(DutyKind.Shoplift, prophet)[Goods.Funds];
        duties.Hourly()[Goods.Funds].ShouldBe(rate * 1.5, 0.001);

        rig.Get<IDutyWork>().Update(30);

        rig.Cult.Funds.ShouldBe((int)(rate * 0.75));
        duties.Waiting(prophet).ShouldBeNull();
    }

    [Test]
    public void FundsComeInALittleAtATime()
    {
        Person prophet = rig.State.Prophet;
        duties.Assign(prophet, DutyKind.Beg, post: rig.Session.Town.First(SiteKind.TownSquare).Id);
        rig.Cult.Funds = 0;

        rig.Run(90);
        int early = rig.Cult.Funds;
        rig.Run(90);

        early.ShouldBeInRange(1, 12);
        rig.Cult.Funds.ShouldBeGreaterThan(early);
    }

    [Test]
    public void TheDaysDutiesAreReportedTogetherInTheEvening()
    {
        rig.State.Minutes = 20 * 60;
        duties.Assign(Follower(), DutyKind.Beg);

        rig.Run((22 * 60) + 30 - rig.State.Clock);

        rig.News.ShouldContain(entry => entry.Text.StartsWith("The day's duties"));
        rig.State.DutyTake.Funds.ShouldBeLessThan(10);
    }

    [Test]
    public void WhoeverIsAwayOrLockedUpGoesBackToTheirDutyAfterwards()
    {
        Person follower = Follower();
        duties.Assign(follower, DutyKind.Beg);
        rig.Get<IFlock>().Jail(follower, 0.1);

        duties.Waiting(follower).ShouldBe("In a cell.");
        rig.Run(3 * 60);

        follower.Doing.ShouldBe(DutyKind.Beg);
        duties.Waiting(follower).ShouldBeNull();
    }

    [Test]
    public void PrintingKeepsTheRentBackAndStopsWhenThereIsPaperEnough()
    {
        Person follower = Follower();
        rig.Cult.Funds = rig.Get<IDailyRound>().Forecast().Upkeep;

        duties.Assign(follower, DutyKind.Print).ShouldBeNull();

        duties.Waiting(follower).ShouldBe($"The {Icon.Funds.Glyph} are being kept for the rent.");

        rig.Cult.Funds = 500;
        rig.Cult.Pamphlets = 60;
        duties.Waiting(follower).ShouldBe($"There are {Icon.Pamphlets.Glyph} enough.");

        rig.Cult.Pamphlets = 0;
        rig.Run(5 * 60);

        rig.Cult.Pamphlets.ShouldBeInRange(20, 60);
        rig.Cult.Funds.ShouldBeLessThan(500);
    }

    [Test]
    public void BakingLeavesTheFaithfulTheirSupper()
    {
        Person baker = Follower();
        List<Person> others = [.. rig.State.People.Where(person => !person.IsProphet && !person.IsFollower).Take(9)];
        others.ForEach(person => person.IsFollower = true);
        int eaten = rig.Get<IDailyRound>().Forecast().SuppliesUsed;
        rig.Cult.Supplies = eaten;

        duties.Assign(baker, DutyKind.BakeSale);

        eaten.ShouldBe(2);
        duties.Waiting(baker).ShouldBe($"The {Icon.Supplies.Glyph} are being kept for supper.");

        rig.Cult.Supplies = eaten + 1;
        duties.Waiting(baker).ShouldNotBe($"The {Icon.Supplies.Glyph} are being kept for supper.");
    }

    [Test]
    public void BuskingEarnsFundsFromPassers()
    {
        Person singer = Follower();
        rig.Cult.ReputationLevel = 3;
        rig.Cult.Funds = 0;
        rig.State.Minutes = 12 * 60;

        duties.Assign(singer, DutyKind.Busk);
        rig.Run(4 * 60);

        rig.Cult.Funds.ShouldBeGreaterThan(0);
        duties.Assign(singer, DutyKind.Busk);
        singer.Doing.ShouldBe(DutyKind.Busk);
    }

    [Test]
    public void PaperIsHandedOutUntilThereIsNone()
    {
        Person follower = Follower();
        rig.Cult.Pamphlets = 6;
        rig.State.Minutes = 12 * 60;

        duties.Assign(follower, DutyKind.Pamphlets);
        rig.Run(5 * 60);

        rig.Cult.Pamphlets.ShouldBe(0);
        duties.Waiting(follower).ShouldBe($"There are no {Icon.Pamphlets.Glyph} left.");
        rig.State.People.Count(person => person.Known && !person.IsFollower).ShouldBeGreaterThan(0);
    }

    [Test]
    public void CrimeDrawsAttentionForAsLongAsItGoesOn()
    {
        rig.Cult.ReputationLevel = 6;
        Person follower = Follower();
        follower.Skills[(int)Skill.Stealth] = 8;

        duties.Assign(follower, DutyKind.Shoplift).ShouldBeNull();
        rig.Run(4 * 60);

        rig.Cult.Heat.ShouldBeGreaterThan(0);
        duties.Notice().ShouldBeGreaterThan(0);
    }

    [Test]
    public void WhatATreatCostsIsToldForTheTreatChosen()
    {
        Person prophet = rig.State.Prophet;
        duties.Assign(prophet, DutyKind.Befriend, Found().Id).ShouldBeNull();
        prophet.Approach = Approach.Meal;
        IDutyRules rules = rig.Get<IDutyRules>();

        rules.Rate(DutyKind.Befriend, prophet).ShouldContain($"10.5{Icon.Funds.Glyph}");

        rules.Short(DutyKind.Befriend, Approach.Meal).ShouldBeNull();
        rig.Cult.Funds = 0;
        rules.Short(DutyKind.Befriend, Approach.Meal).ShouldBe($"There are no {Icon.Funds.Glyph} for it.");
        rules.Short(DutyKind.Befriend).ShouldBeNull();
    }

    [Test]
    public void FollowersCanBeAddedAndTakenOffOneByOne()
    {
        Person first = Follower();
        Person second = Follower();

        duties.Add(DutyKind.Beg).ShouldBeNull();
        duties.Doing(DutyKind.Beg).Count.ShouldBe(1);
        duties.Add(DutyKind.Beg).ShouldBeNull();
        duties.Add(DutyKind.Beg).ShouldBe("No follower is idle.");
        duties.Remove(DutyKind.Beg);

        duties.Idle.ShouldBe(1);
        new[] { first.Doing, second.Doing }.ShouldBe([DutyKind.Beg, null], ignoreOrder: true);
        rig.State.Prophet.Doing.ShouldBeNull();
    }

    [Test]
    public void EveryoneWithoutADutyCanBeGivenOneAndAllCalledOff()
    {
        Person first = Follower();
        Person second = Follower();
        duties.Assign(first, DutyKind.Dig);

        duties.AssignRest(DutyKind.Beg);

        first.Doing.ShouldBe(DutyKind.Dig);
        second.Doing.ShouldBe(DutyKind.Beg);
        rig.State.Prophet.Doing.ShouldBeNull();

        duties.StopAll();

        rig.State.People.ShouldAllBe(person => person.Doing == null);
    }

    [Test]
    public void LeavingTheCultEndsTheDuty()
    {
        Person follower = Follower();
        duties.Assign(follower, DutyKind.Beg);

        rig.Get<IFlock>().Lose(follower, "Gone.");

        follower.Doing.ShouldBeNull();
    }

    [Test]
    public void ErrandsGoFirstToThoseWithNoDuty()
    {
        Person bound = Follower();
        Person idle = Follower();
        duties.Assign(bound, DutyKind.Beg);
        rig.State.Minutes = 18 * 60;

        rig.Get<IMissionBoard>().Volunteer(MissionKind.Collection).ShouldBe(idle.Id);
    }

    [Test]
    public void AStrangerCannotBeTalkedToUntilFoundOut()
    {
        Person drifter = Stranger();
        Person prophet = rig.State.Prophet;
        string refusal = "Find out about them first.";
        duties.Refusal(prophet, DutyKind.Befriend, drifter.Id).ShouldBe(refusal);
        duties.Refusal(prophet, DutyKind.Befriend, drifter.Id, Approach.Meal).ShouldBe(refusal);
        duties.Refusal(prophet, DutyKind.Rite, drifter.Id).ShouldBe(refusal);

        rig.Get<IRecruiting>().Reveal(drifter);

        duties.Assign(prophet, DutyKind.Befriend, drifter.Id).ShouldBeNull();
        rig.Meet(prophet, drifter);
        rig.Get<IDutyWork>().Update(60);
        drifter.Confidence.ShouldBeGreaterThan(0);
    }

    [Test]
    public void BetterStrangersTakeBetterInvestigations()
    {
        IDutyRules rules = rig.Get<IDutyRules>();
        DutyKind[] kinds = [DutyKind.Dig, DutyKind.StakeOut, DutyKind.AskAround, DutyKind.Informant, DutyKind.Wiretap];

        kinds.Select(kind => rules.Unfound(kind).Max(person => person.Tier)).ShouldBe([0, 1, 2, 3, 4]);

        foreach (Person person in rules.Unfound(DutyKind.StakeOut))
        {
            person.Known = true;
        }

        // Nothing is paid for a search that has nobody left to find, though the bins still pay.
        duties.Refusal(rig.State.Prophet, DutyKind.StakeOut).ShouldBe("Nobody is left to find out about that way.");
        rules.Barren(DutyKind.Dig).ShouldBeNull();
    }

    [Test]
    public void TheFirstDepthTurnsUpTwoNamesAtATime()
    {
        rig.Cult.DarkLevel = 1;
        IDutyRules rules = rig.Get<IDutyRules>();
        Site shared = rig.Session.Town.Sites.MaxBy(site => rules.Unfound(DutyKind.Dig, site.Id).Count)!;
        int before = rules.Unfound(DutyKind.Dig, shared.Id).Count;
        before.ShouldBeGreaterThan(1);
        Person prophet = rig.State.Prophet;
        duties.Assign(prophet, DutyKind.Dig, post: shared.Id).ShouldBeNull();
        IDutyWork work = rig.Get<IDutyWork>();
        work.Update(1);
        (prophet.Position, prophet.At) = (prophet.Path.Count > 0 ? prophet.Path.Last() : prophet.Position, prophet.Goal);
        prophet.Path.Clear();

        // Work is counted in steps of five minutes.
        work.Update(rules.Search(DutyKind.Dig, prophet) + 5);

        (before - rules.Unfound(DutyKind.Dig, shared.Id).Count).ShouldBe(2);
    }

    [Test]
    public void TalkEndsByItselfWhereSmallTalkEnds()
    {
        Person drifter = Found();
        drifter.Susceptibility = 1.5;
        drifter.Confidence = rig.Get<INeeds>().Chatter(drifter) - 5;
        Person prophet = rig.State.Prophet;
        duties.Assign(prophet, DutyKind.Befriend, drifter.Id);

        rig.Run(4 * 60);

        prophet.Doing.ShouldBeNull();
        drifter.Confidence.ShouldBe(rig.Get<INeeds>().Chatter(drifter), 0.5);
        duties.Refusal(prophet, DutyKind.Befriend, drifter.Id).ShouldBe("Talk will take you no further. Bring a gift.");
    }

    [Test]
    public void TreatingSomebodyIsPaidForAsItGoes()
    {
        Person drifter = Stranger();
        drifter.Known = true;
        Person prophet = rig.State.Prophet;
        duties.Assign(prophet, DutyKind.Befriend, drifter.Id, Approach.Meal).ShouldBeNull();
        rig.Meet(prophet, drifter);

        rig.Get<IDutyWork>().Update(80);

        rig.Cult.Funds.ShouldBeInRange(185, 187);
        drifter.Confidence.ShouldBeGreaterThan(10);
        rig.Cult.Count(Counter.Gifts).ShouldBe(1);
    }

    [Test]
    public void OnlyTheProphetAndAcolytesWinPeopleOver()
    {
        rig.Cult.ReputationLevel = 6;
        Person drifter = Found();
        Person[] hands = [Follower(), Follower(), Follower(), Follower(), Follower(), Follower(), Follower()];
        Person follower = hands[0];
        string alone = "Only you can win people over, until followers can be raised.";

        duties.Refusal(follower, DutyKind.Befriend, drifter.Id).ShouldBe(alone);
        duties.Refusal(follower, DutyKind.Rite, drifter.Id).ShouldBe(alone);
        foreach (DutyKind kind in new[] { DutyKind.DoorKnocking, DutyKind.Sermon, DutyKind.NightRecruiting })
        {
            duties.Refusal(follower, kind).ShouldBe(alone);
            duties.Refusal(rig.State.Prophet, kind).ShouldBeNull();
        }

        duties.Best(DutyKind.Befriend, drifter.Id).ShouldBe(rig.State.Prophet);
        duties.Add(DutyKind.Sermon).ShouldBe(alone);

        follower.Rank = Rank.Acolyte;

        duties.Refusal(follower, DutyKind.Sermon).ShouldBeNull();
        duties.Assign(follower, DutyKind.Befriend, drifter.Id).ShouldBeNull();
        duties.Worker(drifter.Id).ShouldBe(follower);
        duties.Refusal(rig.State.Prophet, DutyKind.Befriend, drifter.Id).ShouldBe($"{follower.Name} is already at work on them.");

        // A rank lost ends what only it allowed.
        follower.Rank = Rank.Follower;
        rig.Get<IDutyWork>().Update(5);
        follower.Doing.ShouldBeNull();
    }

    [Test]
    public void PreachingToManyTakesFollowersBehindIt()
    {
        Person prophet = rig.State.Prophet;
        Person first = Follower();
        duties.Refusal(prophet, DutyKind.DoorKnocking).ShouldBe("Needs 2 followers behind it.");
        Follower();

        duties.Assign(prophet, DutyKind.DoorKnocking).ShouldBeNull();
        duties.Waiting(prophet).ShouldBeNull();
        rig.Get<IFlock>().Jail(first, 1);

        duties.Waiting(prophet).ShouldBe("Needs 2 followers behind it.");
        prophet.Doing.ShouldBe(DutyKind.DoorKnocking);

        // An Acolyte does not count as standing behind themselves.
        first.JailedUntil = 0;
        first.Rank = Rank.Acolyte;
        duties.Refusal(first, DutyKind.DoorKnocking).ShouldBe("Needs 2 followers behind it.");
    }

    [Test]
    public void WhoeverIsAwayIsSentOnlyWhenThereIsNobodyElse()
    {
        Person away = Follower();
        Person home = Follower();
        away.Skills[(int)Skill.Charm] = 5;
        away.Mission = 1;

        duties.Best(DutyKind.Beg).ShouldBe(home);
    }

    [Test]
    public void AThiefCanBeCaughtBeforeTheHourIsOutAndKeepsToTheirRounds()
    {
        // Dice that always come up against whoever is chancing it.
        rig = new GameRig(dice: new Mock<IDice>().Object);
        rig.Cult.ReputationLevel = 12;
        rig.State.Minutes = 12 * 60;
        duties = rig.Get<IDuties>();
        Person follower = Follower();
        follower.Rank = Rank.Acolyte;
        (follower.Rounds, follower.Fallback) = (true, DutyKind.Shoplift);
        duties.Continue(follower, DutyKind.Shoplift).ShouldBeNull();
        IDutyWork work = rig.Get<IDutyWork>();
        work.Update(1);
        (follower.Position, follower.At) = (follower.Path.Count > 0 ? follower.Path.Last() : follower.Position, follower.Goal);
        follower.Path.Clear();

        work.Update(5);

        follower.JailedUntil.ShouldBeGreaterThan(rig.State.Minutes);
        follower.Doing.ShouldBeNull();
        (follower.Rounds, follower.Fallback).ShouldBe((true, DutyKind.Beg));
    }

    [Test]
    public void AFollowersPaperGetsNoticedButWinsNoTrust()
    {
        Person follower = Follower();
        rig.Cult.Pamphlets = 40;
        rig.State.Minutes = 12 * 60;
        duties.Assign(follower, DutyKind.Pamphlets);

        rig.Run(4 * 60);

        List<Person> outsiders = [.. rig.State.People.Where(person => !person.IsFollower && !person.IsProphet)];
        outsiders.ShouldContain(person => person.Opinion > 0);
        outsiders.ShouldAllBe(person => !person.Known && person.Confidence == 0);
        outsiders.ForEach(person => person.Known = true);

        duties.Stop(follower);
        rig.State.Minutes = 1440 + (12 * 60);
        duties.Assign(rig.State.Prophet, DutyKind.Pamphlets);
        rig.Run(4 * 60);

        outsiders.ShouldContain(person => person.Confidence > 0);
    }

    [Test]
    public void TimeSpentWinningPeopleTeachesAcrossVisits()
    {
        Person drifter = Stranger();
        drifter.Known = true;
        Person prophet = rig.State.Prophet;
        // A lesson all but earned on earlier visits.
        prophet.Studied = (8 * 60) - 30;
        int experience = prophet.Experience;
        duties.Assign(prophet, DutyKind.Befriend, drifter.Id, Approach.Meal).ShouldBeNull();
        rig.Meet(prophet, drifter);

        rig.Get<IDutyWork>().Update(60);

        prophet.Experience.ShouldBe(experience + 1);
    }

    [Test]
    public void RitesOpenOnlyOnceTrustIsComplete()
    {
        Person drifter = Stranger();
        drifter.Known = true;
        drifter.Confidence = 99;
        Person prophet = rig.State.Prophet;
        duties.Refusal(prophet, DutyKind.Rite, drifter.Id).ShouldBe("They must trust you completely first (99 of 100%).");
        duties.Ready.ShouldNotContain(drifter);
        duties.Assign(prophet, DutyKind.Befriend, drifter.Id, Approach.Meal).ShouldBeNull();
        rig.Meet(prophet, drifter);

        rig.Get<IDutyWork>().Update(60);

        prophet.Doing.ShouldBeNull();
        rig.News[^1].Text.ShouldBe($"{drifter.Name} trusts you completely and will sit through rites.");
        duties.Ready.ShouldContain(drifter);
        duties.Refusal(prophet, DutyKind.Rite, drifter.Id).ShouldBeNull();
        duties.Refusal(prophet, DutyKind.Befriend, drifter.Id).ShouldBe("They already trust you completely.");
    }

    [Test]
    public void RitesBringThemHomeAndHoldThemUntilTheyJoin()
    {
        Person drifter = Stranger();
        drifter.Known = true;
        drifter.Confidence = rig.Get<IRecruiting>().Trust;
        drifter.Brainwash = 75;
        Person prophet = rig.State.Prophet;
        duties.Ready.ShouldContain(drifter);

        List<Floater> shown = [];
        rig.Get<ISignals>().Floated += shown.Add;
        duties.Assign(prophet, DutyKind.Rite, drifter.Id).ShouldBeNull();
        rig.Run(60);

        drifter.Attending.ShouldBeTrue();
        drifter.Goal.ShouldBe(rig.Get<IHeadquarters>().Base.Id);

        rig.Run(5 * 60);

        drifter.IsFollower.ShouldBeTrue();
        shown.ShouldContain(floater => floater.Words.EndsWith("brainwashed", StringComparison.Ordinal));
        drifter.Attending.ShouldBeFalse();
        prophet.Doing.ShouldBeNull();
    }

    [Test]
    public void ARiteCalledOffLetsThemGoHome()
    {
        Person drifter = Stranger();
        drifter.Known = true;
        drifter.Confidence = rig.Get<IRecruiting>().Trust;
        duties.Assign(rig.State.Prophet, DutyKind.Rite, drifter.Id);
        rig.Run(60);

        duties.Stop(rig.State.Prophet);
        rig.Run(5);

        drifter.Attending.ShouldBeFalse();
    }

    [Test]
    public void NobodyIsKeptAtTheDoorForARiteThatCannotBePaidFor()
    {
        Person drifter = Stranger();
        drifter.Known = true;
        drifter.Confidence = rig.Get<IRecruiting>().Trust;
        duties.Assign(rig.State.Prophet, DutyKind.Rite, drifter.Id);
        rig.Run(30);
        drifter.Attending.ShouldBeTrue();

        rig.Cult.Funds = 0;
        rig.State.Prophet.Labor.Prepaid.Clear();
        rig.Run(5);

        drifter.Attending.ShouldBeFalse();
        duties.Waiting(rig.State.Prophet).ShouldBe($"There are no {Icon.Funds.Glyph} for it.");
    }

    [Test]
    public void NoRiteIsStartedWithNoRoom()
    {
        Person drifter = Stranger();
        drifter.Known = true;
        drifter.Confidence = rig.Get<IRecruiting>().Trust;
        rig.Cult.SanctumLevel = 0;
        rig.Cult.ReputationLevel = 2;
        rig.Get<IFlock>().Join(rig.State.People.First(person => person.Role == Role.Student));

        duties.Refusal(rig.State.Prophet, DutyKind.Rite, drifter.Id).ShouldBe("No room for another. Cast somebody out, or wait until your reputation opens a bigger home.");
        rig.Cult.ReputationLevel = 3;
        duties.Refusal(rig.State.Prophet, DutyKind.Rite, drifter.Id).ShouldBe("No room for another. Find a bigger home, or cast somebody out.");
        duties.Ready.ShouldBeEmpty();
    }

    [Test]
    public void AScrapLeftOverNeverBuysMoreThanThereIs()
    {
        Person follower = Follower();
        rig.Cult.Pamphlets = 0;
        duties.Assign(follower, DutyKind.Pamphlets);
        follower.Labor.Prepaid[Goods.Pamphlets] = 0.002;

        rig.Run(4 * 60);

        rig.Cult.Pamphlets.ShouldBe(0);
        follower.Labor.Prepaid[Goods.Pamphlets].ShouldBe(0);
    }

    [Test]
    public async Task DutiesAreKeptInTheSavedGame()
    {
        Person follower = Follower();
        duties.Assign(follower, DutyKind.Beg);
        rig.Run(90);
        Person prophet = rig.State.Prophet;
        follower.Rank = Rank.Acolyte;
        rig.Get<ICourtship>().Add(Found());
        (prophet.Rounds, prophet.Fallback) = (true, DutyKind.Dig);

        await rig.Get<ISaveStore>().Write(rig.State);
        GameState read = (await rig.Get<ISaveStore>().Read())!;

        read.People[follower.Id].Doing.ShouldBe(DutyKind.Beg);
        (read.Prophet.Rounds, read.Prophet.Fallback).ShouldBe((true, DutyKind.Dig));
        read.Cult.Listed.ShouldBe(rig.Cult.Listed);
        read.People[follower.Id].Labor.Worked.ShouldBe(follower.Labor.Worked);
        Directory.Delete(rig.Get<SaveOptions>().Folder, true);
    }

    [Test]
    public void SearchingAndOddJobsBringInWhatTheySay()
    {
        Person first = Follower();
        Person second = Follower();
        rig.Cult.Funds = 0;
        rig.Cult.Supplies = 0;
        duties.Assign(first, DutyKind.Dig);
        duties.Assign(second, DutyKind.OddJobs);

        rig.Run(8 * 60);

        rig.Cult.Funds.ShouldBeGreaterThan(20);
        rig.Cult.Supplies.ShouldBeGreaterThan(0);
        duties.Hourly()[Goods.Funds].ShouldBeGreaterThan(0);
    }

    [Test]
    public void SearchingTheTrashFindsOutAboutWhoLivesThereWithoutMeetingThem()
    {
        Person follower = Follower();
        Person resident = rig.State.People.First(person => !person.IsFollower && !person.IsProphet && !person.Known && person.Role == Role.Retiree
            && rig.Session.Town.Sites[person.Home].Kind is SiteKind.House1 or SiteKind.House2 or SiteKind.House3 or SiteKind.House4);

        duties.Assign(follower, DutyKind.Dig, post: resident.Home).ShouldBeNull();
        rig.Run(5 * 60);

        resident.Known.ShouldBeTrue();
        resident.Confidence.ShouldBe(0);
        rig.News.ShouldContain(entry => entry.Text.StartsWith($"{resident.Name} seems"));
    }

    [Test]
    public void DiggersGoWhereSomebodyIsStillUnknown()
    {
        Person follower = Follower();
        Person stranger = rig.State.People.First(person => !person.IsFollower && person.Role == Role.Retiree);
        foreach (Person person in rig.State.People)
        {
            person.Known = person != stranger;
        }

        duties.Assign(follower, DutyKind.Dig);
        rig.Get<IDutyWork>().Update(5);

        follower.Labor.Site.ShouldBeOneOf(stranger.Home, stranger.Work);
    }

    [Test]
    public void SellingKnockingAndTheBarEachDoTheirWork()
    {
        rig.Cult.ReputationLevel = 12;
        rig.Cult.SanctumLevel = 6;
        rig.Cult.Funds = 500;
        rig.Cult.Supplies = 50;
        rig.State.Minutes = 17 * 60;
        Person[] hands = [Follower(), Follower(), Follower(), Follower(), Follower(), Follower(), Follower()];
        // Knocking and the bar take somebody raised to speak for the prophet.
        (hands[1].Rank, hands[2].Rank) = (Rank.Acolyte, Rank.Acolyte);
        DutyKind[] kinds = [DutyKind.BakeSale, DutyKind.DoorKnocking, DutyKind.NightRecruiting, DutyKind.Scavenge, DutyKind.Reagents];
        foreach ((Person person, DutyKind kind) in hands.Zip(kinds))
        {
            duties.Assign(person, kind).ShouldBeNull();
        }

        duties.Assign(rig.State.Prophet, DutyKind.Sermon).ShouldBeNull();
        rig.Run(6 * 60);

        rig.Cult.Essence.ShouldBeGreaterThan(0);
        rig.Cult.Supplies.ShouldBeGreaterThan(40);
        rig.State.People.Count(person => !person.IsFollower && person.Opinion > 0).ShouldBeGreaterThan(5);
    }

    [Test]
    public void PickedPocketsPayAndCanEndInACell()
    {
        // The dice are held against any chance until the moment of being caught.
        double roll = 0.999;
        Mock<IDice> dice = new();
        dice.Setup(mock => mock.Roll()).Returns(() => roll);
        rig = new GameRig(dice: dice.Object);
        duties = rig.Get<IDuties>();
        rig.State.Minutes = 9 * 60;
        rig.State.NextHappening = 1e12;
        rig.Cult.ReputationLevel = 6;
        rig.Cult.SanctumLevel = 2;
        rig.Cult.Funds = 0;
        Person follower = Follower();
        duties.Assign(follower, DutyKind.Pickpocket).ShouldBeNull();
        rig.Run(2 * 60);
        rig.Cult.Funds.ShouldBeGreaterThan(0);
        rig.Cult.Count(Counter.PettyCrimes).ShouldBeGreaterThan(0);
        follower.Doing.ShouldBe(DutyKind.Pickpocket);

        roll = 0;
        rig.Run(10);

        rig.Cult.Count(Counter.Arrests).ShouldBe(1);
        follower.Doing.ShouldBeNull();
    }

    // Carries duties on through a stretch of the clock, with nothing else of the game going on.
    private void Pass(int from, int to)
    {
        IDutyWork work = rig.Get<IDutyWork>();
        for (int minute = from; minute < to; minute += 5)
        {
            rig.State.Minutes = minute;
            work.Update(5);
        }
    }

    private Person Follower()
    {
        Person person = rig.State.People.First(person => !person.IsFollower && person.Role is Role.Drifter or Role.Student);
        rig.Get<IFlock>().Join(person);
        return person;
    }

    private Person Stranger()
        => rig.State.People.First(person => !person.IsFollower && !person.Known && person.Role == Role.Drifter);

    // Somebody an investigation has already turned up.
    private Person Found()
    {
        Person person = Stranger();
        person.Known = true;
        return person;
    }
}
