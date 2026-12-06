namespace Markwardt.CultManager;

internal sealed class WeatherTests(Node testScene) : TestClass(testScene)
{
    private readonly int spell = 360;

    [Test]
    public void TheFirstDayIsClear()
    {
        IWeather weather = new GameRig().Get<IWeather>();

        Enumerable.Range(0, 24).ShouldAllBe(hour => weather.At(hour * 60) == Sky.Clear);
    }

    [Test]
    public void TheSkyFollowsFromTheTownAndTheHour()
    {
        IWeather first = new GameRig(7).Get<IWeather>();
        IWeather again = new GameRig(7).Get<IWeather>();
        List<double> times = [.. Enumerable.Range(0, 400).Select(block => (double)(block * spell))];

        times.Select(first.At).ShouldBe(times.Select(again.At));
        // Mostly dry, with rain at any hour and fog only early in the day.
        times.Count(time => first.At(time) == Sky.Clear).ShouldBeGreaterThan(250);
        times.Count(time => first.At(time) == Sky.Rain).ShouldBeInRange(30, 120);
        times.Where(time => first.At(time) == Sky.Fog).ShouldNotBeEmpty();
        times.Where(time => first.At(time) == Sky.Fog).ShouldAllBe(time => time % 1440 < 720);
    }

    [Test]
    public void ItSaysWhenTheSkyWillChange()
    {
        GameRig rig = new();
        IWeather weather = rig.Get<IWeather>();
        rig.State.Minutes = Next(weather, Sky.Rain) + 5;

        double changes = weather.Changes;

        weather.At(changes - 1).ShouldBe(Sky.Rain);
        weather.At(changes).ShouldNotBe(Sky.Rain);
    }

    [Test]
    public void TheSkyTurningIsToldOnceAtTheHourItComes()
    {
        GameRig rig = new();
        IWeather weather = rig.Get<IWeather>();
        ISkyWatch watch = rig.Get<ISkyWatch>();
        double rain = Next(weather, Sky.Rain);
        rig.State.Minutes = rain + 60;
        int told = rig.News.Count;
        watch.Hour();
        rig.News.Count.ShouldBe(told);

        rig.State.Minutes = rain;
        watch.Hour();

        rig.News.Count.ShouldBe(told + 1);
        rig.News[^1].Text.ShouldBe("Rain begins to fall.");
    }

    [Test]
    public void TheSundayBellIsToldOfAndShownAtTheChurch()
    {
        GameRig rig = new();
        ISkyWatch watch = rig.Get<ISkyWatch>();
        List<EffectKind> shown = [];
        List<Cue> heard = [];
        rig.Get<ISignals>().Effected += (kind, _) => shown.Add(kind);
        rig.Get<ISignals>().Cued += heard.Add;
        rig.State.Minutes = (6 * 1440) + (9 * 60);

        watch.Hour();

        rig.News.Any(item => item.Text == "The church bell rings for Sunday service.").ShouldBeTrue();
        shown.ShouldNotBeEmpty();
        heard.ShouldContain(Cue.Bell);
        int told = rig.News.Count;
        rig.State.Minutes = (6 * 1440) + (11 * 60);
        watch.Hour();
        rig.News.Skip(told).ShouldNotContain(item => item.Text == "The church bell rings for Sunday service.");
    }

    [Test]
    public void TheMarketIsToldOfOnlyAsItOpens()
    {
        GameRig rig = new();
        IWeather weather = rig.Get<IWeather>();
        ISkyWatch watch = rig.Get<ISkyWatch>();
        double day = DrySaturday(weather);
        rig.State.Minutes = day + (9 * 60);
        int told = rig.News.Count;

        watch.Hour();
        rig.News.Count.ShouldBe(told + 1);
        rig.News[^1].Text.ShouldBe("The Saturday market opens in the square.");

        rig.State.Minutes = day + (11 * 60);
        watch.Hour();

        rig.News.Count.ShouldBe(told + 1);
    }

    [Test]
    public void TheWeekBeginsOnAMonday()
    {
        GameState state = new() { Minutes = 8 * 60 };

        state.Weekday.ShouldBe(Weekday.Monday);
        state.Minutes += 5 * 1440;
        state.Weekday.ShouldBe(Weekday.Saturday);
        state.Minutes += 2 * 1440;
        state.Weekday.ShouldBe(Weekday.Monday);
    }

    [Test]
    public void IdlersKeepOutOfTheRainAndPatrolsDoNot()
    {
        GameRig rig = new();
        TownMap town = rig.Session.Town;
        IRoutine routine = rig.Get<IRoutine>();
        List<Person> idlers = [.. rig.State.People.Where(person => person.Role is Role.Retiree or Role.Drifter or Role.Student)];
        double morning = (10 * 60) + 40;

        idlers.Select(person => routine.Next(person, town, morning, 0, Sky.Clear)).ShouldContain(step => town.Sites[step.Site].Type.Outdoor);
        idlers.Select(person => routine.Next(person, town, morning, 0, Sky.Rain)).ShouldNotContain(step => town.Sites[step.Site].Type.Outdoor);
        ITimetable timetable = rig.Get<ITimetable>();
        rig.State.People.Where(person => person.Role == Role.Officer && timetable.At(person, morning).Block == TimeBlock.Work)
            .ShouldAllBe(person => routine.Next(person, town, morning, 0, Sky.Rain) == routine.Next(person, town, morning, 0, Sky.Clear));
    }

    [Test]
    public void TheSaturdayMarketFillsTheSquareUnlessItRains()
    {
        GameRig rig = new();
        TownMap town = rig.Session.Town;
        IRoutine routine = rig.Get<IRoutine>();
        int square = town.First(SiteKind.TownSquare).Id;
        double noon = 11 * 60;

        int Crowd(int day, Sky sky) => rig.State.People.Count(person => !person.IsProphet && routine.Next(person, town, (day * 1440) + noon, 0, sky).Site == square);

        Crowd(5, Sky.Clear).ShouldBeGreaterThan(Crowd(2, Sky.Clear) * 2);
        Crowd(5, Sky.Rain).ShouldBeLessThan(Crowd(5, Sky.Clear) / 2);
    }

    [Test]
    public void StudentsHaveTheWeekendToThemselves()
    {
        GameRig rig = new();
        TownMap town = rig.Session.Town;
        IRoutine routine = rig.Get<IRoutine>();
        List<Person> students = [.. rig.State.People.Where(person => person.Role == Role.Student)];
        double noon = 11 * 60;

        students.ShouldAllBe(person => routine.Next(person, town, (2 * 1440) + noon, 0, Sky.Clear).Activity == Activity.Studying);
        students.ShouldNotContain(person => routine.Next(person, town, (5 * 1440) + noon, 0, Sky.Clear).Activity == Activity.Studying);
        students.ShouldNotContain(person => routine.Next(person, town, (6 * 1440) + noon, 0, Sky.Clear).Activity == Activity.Studying);
    }

    [Test]
    public void TheMarketAndTheRainAreToldOf()
    {
        GameRig rig = new();
        IWeather weather = rig.Get<IWeather>();
        IAlmanac almanac = rig.Get<IAlmanac>();

        rig.State.Minutes = 600;
        almanac.Market.ShouldBeFalse();

        rig.State.Minutes = DrySaturday(weather) + 600;
        almanac.Market.ShouldBeTrue();
        almanac.Words.ShouldContain("Saturday");
        almanac.Words.ShouldContain("Market in the square until 15:00");

        rig.State.Minutes = Next(weather, Sky.Rain) + 5;
        almanac.Words.ShouldContain("Rain until");
    }

    private double Next(IWeather weather, Sky sky)
        => Enumerable.Range(0, 2000).Select(block => (double)(block * spell)).First(time => weather.At(time) == sky);

    private double DrySaturday(IWeather weather)
        => Enumerable.Range(0, 100).Select(week => (double)((5 + (week * 7)) * 1440)).First(day => weather.At(day + 600) != Sky.Rain);
}
