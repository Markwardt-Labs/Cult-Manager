namespace Markwardt.CultManager;

/// <summary>
/// Divides everybody's days into sleep, home, work and time of their own, from when they get up and the shift
/// they work. It is repeatable, so nothing but those hours is saved.
/// </summary>
internal interface ITimetable
{
    /// <summary>
    /// Gets where somebody is in their day.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="minutes">The game time in minutes since the start.</param>
    /// <returns>The stretch.</returns>
    Stretch At(Person person, double minutes);

    /// <summary>
    /// Gets how many hours of every day somebody is up.
    /// </summary>
    double Waking { get; }

    /// <summary>
    /// Tells whether somebody kept at a duty is in bed: the eight hours before they rise, the same every day so that
    /// each day has the same hours of work in it.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="minutes">The game time.</param>
    /// <returns>Whether they are.</returns>
    bool Asleep(Person person, double minutes);

    /// <summary>
    /// Tells why somebody cannot be asked anywhere just now.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="minutes">The game time.</param>
    /// <returns>The reason, or null if they are up and not at work.</returns>
    string? Occupied(Person person, double minutes);

    /// <summary>
    /// Gets the hours somebody works, in words.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The words.</returns>
    string Hours(Person person);
}

/// <inheritdoc />
internal sealed class Timetable : ITimetable
{
    private readonly double day = 1440;
    // Sixteen hours up and eight asleep.
    private readonly double waking = 960;
    private readonly double rising = 60;
    private readonly double settling = 45;
    private readonly double leaving = 45;
    private readonly double travelling = 20;

    /// <inheritdoc />
    public double Waking => waking / 60;

    /// <inheritdoc />
    public bool Asleep(Person person, double minutes)
        => (((minutes - person.Rises) % day) + day) % day >= waking;

    /// <inheritdoc />
    public Stretch At(Person person, double minutes)
    {
        double body = minutes - person.Rises;
        int today = (int)Math.Floor(body / day);
        // No two days run quite to the same clock.
        double late = (Hash(person.Id, today) % 41) - 20.0;
        double offset = body - (today * day) - late;
        offset = ((offset % day) + day) % day;
        double starts = ((person.ShiftStart - person.Rises) % (int)day + day) % day;
        if (person.ShiftMinutes > 0 && Works(person, (today * day) + person.Rises + starts))
        {
            double ends = starts + person.ShiftMinutes;
            return Among(offset,
                (TimeBlock.Home, Math.Min(rising, starts - travelling)),
                (TimeBlock.Free, starts - leaving),
                (TimeBlock.Home, starts - travelling),
                (TimeBlock.Work, ends),
                (TimeBlock.Free, waking - settling),
                (TimeBlock.Home, waking),
                (TimeBlock.Sleep, day));
        }

        return Among(offset, (TimeBlock.Home, rising), (TimeBlock.Free, waking - settling), (TimeBlock.Home, waking), (TimeBlock.Sleep, day));
    }

    /// <inheritdoc />
    public string? Occupied(Person person, double minutes)
    {
        Stretch stretch = At(person, minutes);
        // Rounded, or the words would flicker between two minutes as the sums come out a hair apart.
        string clock = Clock((int)(Math.Round(minutes + stretch.Left) % day));
        return stretch.Block switch
        {
            TimeBlock.Sleep => $"They are asleep until about {clock}.",
            TimeBlock.Work => $"They are at work until about {clock}.",
            _ => null,
        };
    }

    /// <inheritdoc />
    public string Hours(Person person)
    {
        if (person.ShiftMinutes <= 0)
        {
            return $"No job. Up about {Clock(person.Rises)}.";
        }

        List<string> off = [.. Enum.GetValues<Weekday>().Where(weekday => (person.DaysOff & (1 << (int)weekday)) != 0).Select(weekday => weekday.ToString())];
        string rest = off.Count == 0 ? "every day" : $"off {string.Join(" and ", off)}";
        string work = person.Role == Role.Student ? "Classes" : "Works";
        return $"{work} {Clock(person.ShiftStart)} to {Clock((person.ShiftStart + person.ShiftMinutes) % (int)day)}, {rest}.";
    }

    private string Clock(int minute)
        => $"{minute / 60:00}:{minute % 60:00}";

    // A shift belongs to the day it begins on, however far past midnight it runs.
    private bool Works(Person person, double begins)
    {
        int weekday = (((int)Math.Floor(begins / day) % 7) + 7) % 7;
        return (person.DaysOff & (1 << weekday)) == 0;
    }

    // The ends are in the order they come; a stretch whose end is not after the last one is left out.
    private Stretch Among(double offset, params ReadOnlySpan<(TimeBlock Block, double End)> stretches)
    {
        double from = 0;
        foreach ((TimeBlock block, double end) in stretches)
        {
            if (offset < end)
            {
                return new(block, offset - from, end - offset);
            }

            from = Math.Max(from, end);
        }

        return new(TimeBlock.Sleep, offset - from, day - offset);
    }

    private uint Hash(int person, int date)
    {
        unchecked
        {
            uint h = ((uint)person * 374761393u) + ((uint)date * 668265263u) + 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }
    }
}
