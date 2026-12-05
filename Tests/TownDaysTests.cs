namespace Markwardt.CultManager;

internal sealed class TownDaysTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private ITimetable timetable = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        rig.State.NextHappening = 1e12;
        timetable = rig.Get<ITimetable>();
    }

    [Test]
    public void SomebodyHasTimeToThemselvesAtEveryHourOfTheWeek()
    {
        List<int> least = [.. Enumerable.Range(0, 7 * 48).Select(half => Townsfolk().Count(person => timetable.At(person, half * 30).Block == TimeBlock.Free))];

        least.Min().ShouldBeGreaterThanOrEqualTo(5);
        // Far more are about of an evening than in the small hours.
        least[(2 * 48) + 36].ShouldBeGreaterThan(least[(2 * 48) + 6] * 3);
    }

    [Test]
    public void EverybodyHasAHomeWithRoomForThemSuitedToTheirMeans()
    {
        TownMap town = rig.Session.Town;
        foreach (IGrouping<int, Person> household in Townsfolk().GroupBy(person => person.Home))
        {
            household.Count().ShouldBeLessThanOrEqualTo(town.Sites[household.Key].Type.Residents);
        }

        Townsfolk().Where(person => town.Sites[person.Home].Kind == SiteKind.Mansion).ShouldAllBe(person => person.Wealth >= 4);
        Townsfolk().Where(person => person.Wealth >= 4).ShouldAllBe(person => town.Sites[person.Home].Kind == SiteKind.Mansion);
        Townsfolk().Where(person => town.Sites[person.Home].Kind == SiteKind.Tent).ShouldAllBe(person => person.Wealth == 1);
    }

    [Test]
    public void EveryJobHasRealHoursAtARealPlace()
    {
        foreach (Person person in Townsfolk().Where(person => person.Role is not (Role.Retiree or Role.Drifter)))
        {
            person.Work.ShouldBeGreaterThanOrEqualTo(0, person.Name);
            person.ShiftMinutes.ShouldBeGreaterThan(0, person.Name);
            // A week holds work, sleep, home and time of their own.
            HashSet<TimeBlock> week = [.. Enumerable.Range(0, 7 * 96).Select(quarter => timetable.At(person, quarter * 15).Block)];
            week.Count.ShouldBe(4, $"{person.Name}, {timetable.Hours(person)}");
        }
    }

    [Test]
    public void TheSameShiftRunsToADifferentClockAndDifferentPastimesFromDayToDay()
    {
        Person retiree = Townsfolk().First(person => person.Role == Role.Retiree);
        IRoutine routine = rig.Get<IRoutine>();
        List<string> days = [.. Enumerable.Range(0, 5).Select(day => string.Join(',', Enumerable.Range(0, 48).Select(half => routine.Next(retiree, rig.Session.Town, (day * 1440) + (half * 30), 0, Sky.Clear).Site)))];

        days.Distinct().Count().ShouldBeGreaterThan(3);
    }

    [Test]
    public void PlansChangingAllAtOnceAreActedOnOverSeveralSteps()
    {
        List<Person> townsfolk = [.. rig.State.People.Where(person => !person.IsProphet && !person.Gone)];
        townsfolk.ForEach(person => (person.At, person.Goal) = (-1, -1));
        ITownLife life = rig.Get<ITownLife>();

        life.Update(0.2);
        int first = townsfolk.Count(person => person.Goal >= 0);
        for (int step = 0; step < 100; step++)
        {
            life.Update(0.2);
        }

        first.ShouldBeInRange(1, 6);
        townsfolk.ShouldAllBe(person => person.Goal >= 0);
    }

    [Test]
    public void BeggingPaysLessWhenFewHaveTimeToStop()
    {
        IDutyRules rules = rig.Get<IDutyRules>();
        int square = rig.Session.Town.First(SiteKind.TownSquare).Id;
        Settle(17 * 60);
        double evening = rules.Yields(DutyKind.Beg, null, square)[Goods.Money];

        Settle(1440 + (3 * 60));
        double night = rules.Yields(DutyKind.Beg, null, square)[Goods.Money];

        evening.ShouldBeGreaterThan(night * 3);
    }

    [Test]
    public void NobodyIsAskedOutFromTheirBedOrTheirWork()
    {
        Person banker = Townsfolk().First(person => person.Role == Role.Banker);
        // A Monday, mid-morning and the middle of the night.
        timetable.Occupied(banker, 11 * 60).ShouldNotBeNull().ShouldStartWith("They are at work");
        timetable.Occupied(banker, 1440 + (2 * 60)).ShouldNotBeNull().ShouldStartWith("They are asleep");
        rig.State.Minutes = 11 * 60;
        Person prophet = rig.State.Prophet;

        rig.Get<IMeetings>().Gather(prophet, banker).ShouldBeFalse();

        prophet.Labor.Idle.ShouldNotBeNull().ShouldStartWith("They are at work");
        banker.Engaged.ShouldBeFalse();
    }

    [Test]
    public void TheShopsMustBeOpenToBeStolenFrom()
    {
        IDutyRules rules = rig.Get<IDutyRules>();
        Person prophet = rig.State.Prophet;
        rig.State.Cult.ReputationLevel = 12;
        rig.State.Cult.Money = 100;
        prophet.Doing = DutyKind.Print;

        rig.State.Minutes = 2 * 60;
        rules.Obstacle(prophet).ShouldBe("Everywhere is shut at this hour.");

        rig.State.Minutes = 10 * 60;
        rules.Obstacle(prophet).ShouldBeNull();
    }

    private IEnumerable<Person> Townsfolk()
        => rig.State.People.Where(person => !person.IsProphet);

    // Puts everybody where their day has them at a time, by living through the two hours before it.
    private void Settle(double minutes)
    {
        rig.State.Minutes = minutes - 120;
        rig.Run(120);
    }
}
