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
    public void TheBarAndTheClubAreBusyLateOnAWeekendNight()
    {
        IRoutine routine = rig.Get<IRoutine>();
        TownMap town = rig.Session.Town;
        int[] places = [town.First(SiteKind.Bar).Id, town.First(SiteKind.Nightclub).Id];
        double night = (4 * 1440) + (22.5 * 60);

        Townsfolk().Count(person => timetable.At(person, night).Block == TimeBlock.Free && places.Contains(routine.Next(person, town, night, 0, Sky.Clear).Site)).ShouldBeGreaterThan(50);
    }

    [Test]
    public void EverybodyHasAHomeWithRoomForThemSuitedToTheirMeans()
    {
        TownMap town = rig.Session.Town;
        foreach (IGrouping<int, Person> household in Townsfolk().Where(person => person.Home >= 0).GroupBy(person => person.Home))
        {
            household.Count().ShouldBeLessThanOrEqualTo(town.Sites[household.Key].Type.Residents);
        }

        Townsfolk().Where(person => person.Home >= 0 && town.Sites[person.Home].Kind == SiteKind.Mansion).ShouldAllBe(person => person.Wealth >= 4);
        Townsfolk().Where(person => person.Wealth >= 4).ShouldAllBe(person => town.Sites[person.Home].Kind == SiteKind.Mansion);
        Townsfolk().Where(person => person.Home < 0).ShouldAllBe(person => person.Role == Role.Drifter);
        Townsfolk().Where(person => person.Role == Role.Drifter).ShouldAllBe(person => person.Home < 0);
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
    public void DriftersSleepOnTheGroundInFrontOfABusinessAndLaterGetUp()
    {
        IRoutine routine = rig.Get<IRoutine>();
        TownMap town = rig.Session.Town;
        foreach (Person drifter in Townsfolk().Where(person => person.Role == Role.Drifter))
        {
            double night = Enumerable.Range(0, 48).Select(half => half * 30.0).First(minutes => timetable.At(drifter, minutes).Block == TimeBlock.Sleep);
            ScheduleStep asleep = routine.Next(drifter, town, night, 0, Sky.Clear);

            asleep.Activity.ShouldBe(Activity.Sleeping);
            asleep.Outside.ShouldBeTrue();
            asleep.Site.ShouldBe(town.Roost(drifter).Id);
            town.Sites[asleep.Site].Type.Outdoor.ShouldBeFalse();
            Enumerable.Range(0, 48).Select(half => routine.Next(drifter, town, half * 30.0, 0, Sky.Clear)).Any(step => step.Activity != Activity.Sleeping).ShouldBeTrue();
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
    public void NobodyIsAskedOutFromTheirBedOrTheirWork()
    {
        Person banker = Townsfolk().First(person => person.Role == Role.Banker);
        // A Monday, mid-morning and the middle of the night.
        timetable.Occupied(banker, 11 * 60).ShouldNotBeNull().ShouldStartWith("They are at work");
        timetable.Occupied(banker, 1440 + (2 * 60)).ShouldNotBeNull().ShouldStartWith("They are asleep");
        rig.State.Minutes = 11 * 60;
        Person prophet = rig.State.Prophet;

        rig.Get<IMeetings>().Possible(prophet, banker).ShouldBeFalse();
        rig.Get<IMeetings>().Gather(prophet, banker).ShouldBeFalse();

        banker.Engaged.ShouldBeFalse();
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
