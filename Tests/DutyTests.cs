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
        rig.Cult.Stage = 9;
        rig.Cult.SanctumLevel = 2;
        rig.Cult.Money = 200;
        rig.State.Minutes = 9 * 60;
        // Nothing happens by chance while a test watches the money.
        rig.State.NextHappening = 1e12;
    }

    [Test]
    public void OnlyDutiesAlreadyLearnedAreOffered()
    {
        rig.Cult.Stage = 1;

        duties.Offered.ShouldBe([DutyKind.Beg]);
        duties.Assign(rig.State.Prophet, DutyKind.Shoplift).ShouldBe("Not yet learned.");
        rig.State.Prophet.Doing.ShouldBeNull();

        rig.Cult.Stage = 26;
        duties.Offered.ShouldContain(DutyKind.Shoplift);
        duties.Offered.ShouldNotContain(DutyKind.Befriend);
        duties.Offered.ShouldNotContain(DutyKind.Rite);
    }

    [Test]
    public void BeggingCarriesOnByDayAndNightWithoutBeingAskedAgain()
    {
        Person prophet = rig.State.Prophet;
        rig.Cult.Money = 0;

        duties.Assign(prophet, DutyKind.Beg).ShouldBeNull();
        rig.Run(3 * 60);
        int morning = rig.Cult.Money;
        // The small hours, past the rent falling due.
        rig.State.Minutes = 1440 + 60;
        rig.Run(3 * 60);

        morning.ShouldBeGreaterThan(5);
        rig.Cult.Money.ShouldBeGreaterThan(morning + 5);
        prophet.Doing.ShouldBe(DutyKind.Beg);
        rig.Cult.Count(Counter.Begs).ShouldBeGreaterThanOrEqualTo(4);
        rig.State.Missions.ShouldBeEmpty();
    }

    [Test]
    public void MoneyComesInALittleAtATime()
    {
        Person prophet = rig.State.Prophet;
        duties.Assign(prophet, DutyKind.Beg, post: rig.Session.Town.First(SiteKind.TownSquare).Id);
        rig.Cult.Money = 0;

        rig.Run(90);
        int early = rig.Cult.Money;
        rig.Run(90);

        early.ShouldBeInRange(1, 12);
        rig.Cult.Money.ShouldBeGreaterThan(early);
    }

    [Test]
    public void TheDaysDutiesAreReportedTogetherInTheEvening()
    {
        rig.State.Minutes = 20 * 60;
        duties.Assign(Follower(), DutyKind.Beg);

        rig.Run((22 * 60) + 30 - rig.State.Clock);

        rig.State.Journal.ShouldContain(entry => entry.Text.StartsWith("The day's duties"));
        rig.State.DutyTake.Money.ShouldBeLessThan(10);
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
        rig.Cult.Money = rig.Get<IDailyRound>().Forecast().Upkeep;

        duties.Assign(follower, DutyKind.Print).ShouldBeNull();

        duties.Waiting(follower).ShouldBe("The money is being kept for the rent.");

        rig.Cult.Money = 500;
        rig.Cult.Pamphlets = 60;
        duties.Waiting(follower).ShouldBe("There are pamphlets enough.");

        rig.Cult.Pamphlets = 0;
        rig.Run(5 * 60);

        rig.Cult.Pamphlets.ShouldBeInRange(20, 60);
        rig.Cult.Money.ShouldBeLessThan(500);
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
        duties.Waiting(follower).ShouldBe("There are no pamphlets left.");
        rig.State.People.Count(person => person.Known && !person.IsFollower).ShouldBeGreaterThan(0);
    }

    [Test]
    public void CrimeDrawsAttentionForAsLongAsItGoesOn()
    {
        rig.Cult.Stage = 11;
        Person follower = Follower();
        follower.Skills[(int)Skill.Stealth] = 8;

        duties.Assign(follower, DutyKind.Shoplift).ShouldBeNull();
        rig.Run(4 * 60);

        rig.Cult.Heat.ShouldBeGreaterThan(0);
        duties.Notice().ShouldBeGreaterThan(0);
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
    public void TalkLearnsWhoSomebodyIsAndThenBuildsTrustGradually()
    {
        Person drifter = Stranger();
        Person prophet = rig.State.Prophet;

        duties.Assign(prophet, DutyKind.Befriend, drifter.Id).ShouldBeNull();
        rig.Meet(prophet, drifter);
        IDutyWork work = rig.Get<IDutyWork>();
        work.Update(15);
        drifter.Known.ShouldBeFalse();
        work.Update(10);
        drifter.Known.ShouldBeTrue();
        rig.Cult.Count(Counter.Talks).ShouldBe(1);
        work.Update(60);
        double early = drifter.Confidence;
        rig.Meet(prophet, drifter);
        work.Update(60);

        early.ShouldBeGreaterThan(0);
        drifter.Confidence.ShouldBeGreaterThan(early);
        prophet.Doing.ShouldBe(DutyKind.Befriend);
    }

    [Test]
    public void BeforeTrustCanBeBuiltTalkingOnlyFindsOut()
    {
        rig.Cult.Stage = 2;
        Person drifter = Stranger();
        Person prophet = rig.State.Prophet;
        duties.Assign(prophet, DutyKind.Befriend, drifter.Id).ShouldBeNull();
        rig.Meet(prophet, drifter);

        rig.Get<IDutyWork>().Update(25);

        drifter.Known.ShouldBeTrue();
        prophet.Doing.ShouldBeNull();
    }

    [Test]
    public void TalkEndsByItselfWhereSmallTalkEnds()
    {
        Person drifter = Stranger();
        drifter.Known = true;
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

        rig.Get<IDutyWork>().Update(120);

        rig.Cult.Money.ShouldBeInRange(185, 187);
        drifter.Confidence.ShouldBeGreaterThan(10);
        rig.Cult.Count(Counter.Gifts).ShouldBe(1);
    }

    [Test]
    public void OnlyTheTrustedBringGiftsAndNobodyIsWorkedOnTwice()
    {
        Person drifter = Stranger();
        Person follower = Follower();

        duties.Refusal(follower, DutyKind.Befriend, drifter.Id, Approach.Coffee).ShouldBe("Only you or an Acolyte can bring gifts.");
        duties.Refusal(rig.State.Prophet, DutyKind.Befriend, drifter.Id, Approach.Coffee).ShouldBe("Talk to them first.");
        duties.Assign(follower, DutyKind.Befriend, drifter.Id).ShouldBeNull();

        duties.Worker(drifter.Id).ShouldBe(follower);
        duties.Refusal(rig.State.Prophet, DutyKind.Befriend, drifter.Id).ShouldBe($"{follower.Name} is already at work on them.");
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
        rig.State.Journal[^1].Text.ShouldBe($"{drifter.Name} trusts you completely and will sit through rites.");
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
        drifter.Brainwash = 85;
        Person prophet = rig.State.Prophet;
        duties.Ready.ShouldContain(drifter);

        duties.Assign(prophet, DutyKind.Rite, drifter.Id).ShouldBeNull();
        rig.Run(60);

        drifter.Attending.ShouldBeTrue();
        drifter.Goal.ShouldBe(rig.Get<IHeadquarters>().Base.Id);

        rig.Run(5 * 60);

        drifter.IsFollower.ShouldBeTrue();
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

        rig.Cult.Money = 0;
        rig.State.Prophet.Labor.Prepaid.Clear();
        rig.Run(5);

        drifter.Attending.ShouldBeFalse();
        duties.Waiting(rig.State.Prophet).ShouldBe("There is no money for it.");
    }

    [Test]
    public void NoRiteIsStartedWithNoRoom()
    {
        Person drifter = Stranger();
        drifter.Known = true;
        drifter.Confidence = rig.Get<IRecruiting>().Trust;
        rig.Cult.SanctumLevel = 0;
        rig.Cult.Stage = 4;
        rig.Get<IFlock>().Join(rig.State.People.First(person => person.Role == Role.Student));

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

        await rig.Get<ISaveStore>().Write(rig.State);
        GameState read = (await rig.Get<ISaveStore>().Read())!;

        read.People[follower.Id].Doing.ShouldBe(DutyKind.Beg);
        read.People[follower.Id].Labor.Worked.ShouldBe(follower.Labor.Worked);
        File.Delete(rig.Get<SaveOptions>().Path);
    }

    [Test]
    public async Task AGameSavedBeforeDutiesRanByThemselvesStillOpens()
    {
        Person follower = Follower();
        follower.Mission = 7;
        rig.State.Missions.Add(new Mission { Id = 7, Kind = MissionKind.Vigil, Members = [0] });
        ISaveStore store = rig.Get<ISaveStore>();
        await store.Write(rig.State);
        string path = rig.Get<SaveOptions>().Path;
        string old = (await File.ReadAllTextAsync(path)).Replace("\"Version\":3", "\"Version\":2").Replace("\"Vigil\"", "\"Pamphlets\"");
        await File.WriteAllTextAsync(path, old);

        GameState? read = await store.Read();

        read!.Version.ShouldBe(3);
        read.Missions.ShouldBeEmpty();
        read.People[follower.Id].Mission.ShouldBe(0);
        File.Delete(path);
    }

    [Test]
    public void SearchingAndOddJobsBringInWhatTheySay()
    {
        Person first = Follower();
        Person second = Follower();
        rig.Cult.Money = 0;
        rig.Cult.Supplies = 0;
        duties.Assign(first, DutyKind.Dig);
        duties.Assign(second, DutyKind.OddJobs);

        rig.Run(8 * 60);

        rig.Cult.Money.ShouldBeGreaterThan(20);
        rig.Cult.Supplies.ShouldBeGreaterThan(0);
        duties.Hourly()[Goods.Money].ShouldBeGreaterThan(0);
    }

    [Test]
    public void SearchingTheTrashLearnsWhoLivesThereWithoutMeetingThem()
    {
        Person follower = Follower();
        Person resident = rig.State.People.First(person => !person.IsFollower && !person.IsProphet && !person.Known
            && rig.Session.Town.Sites[person.Home].Kind is SiteKind.House1 or SiteKind.House2 or SiteKind.House3 or SiteKind.House4);

        duties.Assign(follower, DutyKind.Dig, post: resident.Home).ShouldBeNull();
        rig.Run(5 * 60);

        resident.Known.ShouldBeTrue();
        resident.Confidence.ShouldBe(0);
        rig.State.Journal.ShouldContain(entry => entry.Text.StartsWith($"From the bins: {resident.Name} seems"));
    }

    [Test]
    public void DiggersGoWhereSomebodyIsStillUnknown()
    {
        Person follower = Follower();
        Person stranger = rig.State.People.First(person => !person.IsFollower && person.Role == Role.Worker);
        foreach (Person person in rig.State.People)
        {
            person.Known = person != stranger;
        }

        duties.Assign(follower, DutyKind.Dig);
        rig.Get<IDutyWork>().Update(5);

        follower.Labor.Site.ShouldBeOneOf(stranger.Home, stranger.Work);
    }

    [Test]
    public void ACrowdMakesBeggingPayBetterThanOddJobsAndAnEmptyPlaceWorse()
    {
        IDutyRules rules = rig.Get<IDutyRules>();
        int square = rig.Session.Town.First(SiteKind.TownSquare).Id;
        double jobs = rules.Yields(DutyKind.OddJobs)[Goods.Money];
        List<Person> townsfolk = [.. rig.State.People.Skip(1)];
        townsfolk.ForEach(person => person.Gone = true);
        double quiet = rules.Yields(DutyKind.Beg, site: square)[Goods.Money];

        foreach (Person person in townsfolk.Take(20))
        {
            (person.Gone, person.At) = (false, square);
            person.Path.Clear();
        }

        quiet.ShouldBeLessThan(jobs);
        rules.Yields(DutyKind.Beg, site: square)[Goods.Money].ShouldBeGreaterThan(jobs);
    }

    [Test]
    public void SellingKnockingAndTheBarEachDoTheirWork()
    {
        rig.Cult.Stage = 26;
        rig.Cult.SanctumLevel = 6;
        rig.Cult.Money = 500;
        rig.Cult.Supplies = 50;
        rig.State.Minutes = 17 * 60;
        Person[] hands = [Follower(), Follower(), Follower(), Follower(), Follower()];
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
        rig.Cult.Stage = 11;
        rig.Cult.Money = 0;
        Person follower = Follower();
        follower.Skills[(int)Skill.Stealth] = 1;
        duties.Assign(follower, DutyKind.Pickpocket);

        for (int hour = 0; hour < 96 && follower.Doing is not null; hour++)
        {
            rig.Run(60);
        }

        rig.Cult.Count(Counter.PettyCrimes).ShouldBeGreaterThan(0);
        rig.Cult.Count(Counter.Arrests).ShouldBeGreaterThan(0);
        follower.Doing.ShouldBeNull();
    }

    private Person Follower()
    {
        Person person = rig.State.People.First(person => !person.IsFollower && person.Role is Role.Drifter or Role.Student);
        rig.Get<IFlock>().Join(person);
        return person;
    }

    private Person Stranger()
        => rig.State.People.First(person => !person.IsFollower && !person.Known && person.Role == Role.Drifter);
}
