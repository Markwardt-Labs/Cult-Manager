namespace Markwardt.CultManager;

/// <summary>
/// Decides where somebody's daily life takes them. It is repeatable: the same person at the same time
/// of the same day always answers the same.
/// </summary>
internal interface IRoutine
{
    /// <summary>
    /// Gets where somebody means to be.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="town">The town.</param>
    /// <param name="minutes">The game time in minutes since the start.</param>
    /// <param name="gathering">Where the cult gathers of an evening.</param>
    /// <param name="sky">The weather, which drives idlers indoors and calls off the market.</param>
    /// <returns>The place and activity.</returns>
    ScheduleStep Next(Person person, TownMap town, double minutes, int gathering, Sky sky);
}

/// <inheritdoc />
internal sealed class Routine : IRoutine
{
    private readonly SiteKind[] errands = [SiteKind.Supermarket, SiteKind.Supermarket, SiteKind.Convenience, SiteKind.Hardware, SiteKind.PostOffice, SiteKind.Bank, SiteKind.Laundromat, SiteKind.GasStation, SiteKind.Library];
    private readonly SiteKind[] leisure = [SiteKind.Park, SiteKind.TownSquare, SiteKind.TownSquare, SiteKind.Diner, SiteKind.Park, SiteKind.Library];
    private readonly SiteKind[] shelters = [SiteKind.Diner, SiteKind.Library, SiteKind.Supermarket, SiteKind.PostOffice, SiteKind.Laundromat];
    private readonly SiteKind[] rounds = [SiteKind.TownSquare, SiteKind.Park, SiteKind.Bank, SiteKind.Supermarket, SiteKind.Bar, SiteKind.School, SiteKind.GasStation, SiteKind.Warehouse, SiteKind.Cemetery, SiteKind.TownHall, SiteKind.Diner];

    /// <inheritdoc />
    public ScheduleStep Next(Person person, TownMap town, double minutes, int gathering, Sky sky)
    {
        // Everyone keeps slightly different hours, so the town does not move all at once.
        int jitter = (int)(Hash(person.Id, 0, 7) % 61) - 30;
        double shifted = minutes - jitter;
        int day = (int)Math.Floor(shifted / 1440);
        int clock = (int)(shifted - (day * 1440));
        double hour = clock / 60.0;
        ScheduleStep home = new(person.Home, hour is >= 22 or < 6 ? Activity.Sleeping : Activity.AtHome);
        if (person.IsFollower && hour is >= 19 and < 21.5 && Hash(person.Id, day, 3) % 3 == 0)
        {
            return new ScheduleStep(gathering, Activity.Gathering);
        }

        ScheduleStep step = person.Role switch
        {
            Role.Officer => Police(person, town, day, hour, home),
            Role.Bartender => hour is >= 16 or < 2 ? Work(person) : hour is >= 13 and < 15 ? Pick(town, errands, person.Id, day, 1, Activity.Shopping) : home,
            Role.Drifter => Drift(person, town, day, clock, home),
            Role.Retiree => Retire(person, town, day, hour, home),
            Role.Student => hour switch
            {
                >= 8.5 and < 14 when day % 7 < 5 => new ScheduleStep(person.Work, Activity.Studying),
                >= 10 and < 14 => Pick(town, leisure, person.Id, day, clock / 120, Activity.Relaxing),
                >= 14 and < 18 => Pick(town, leisure, person.Id, day, clock / 120, Activity.Relaxing),
                >= 19 and < 23 when Hash(person.Id, day, 4) % 3 == 0 => new ScheduleStep(town.First(SiteKind.Nightclub).Id, Activity.Drinking),
                _ => home,
            },
            Role.Priest => hour is >= 7 and < 20 ? (hour is >= 12 and < 13 ? new ScheduleStep(town.First(SiteKind.Cemetery).Id, Activity.Praying) : Work(person)) : home,
            _ => Employed(person, town, day, hour, home),
        };

        if (sky != Sky.Rain && day % 7 == 5 && hour is >= 9 and < 15 && AtLeisure(step) && Hash(person.Id, day, 12) % 2 == 0)
        {
            return new ScheduleStep(town.First(SiteKind.TownSquare).Id, Activity.Shopping);
        }

        // Nobody idles out of doors in the rain, though patrols and the cult's own meetings carry on.
        if (sky == Sky.Rain && AtLeisure(step) && town.Sites[step.Site].Type.Outdoor)
        {
            uint shelter = Hash(person.Id, day, 13) % (uint)(shelters.Length + 1);
            return shelter < shelters.Length ? new ScheduleStep(town.First(shelters[shelter]).Id, Activity.Relaxing) : new ScheduleStep(person.Home, Activity.AtHome);
        }

        return step;
    }

    // Time that is their own, to spend elsewhere if something draws or drives them.
    private bool AtLeisure(ScheduleStep step)
        => step.Activity is Activity.Relaxing or Activity.Shopping or Activity.Eating or Activity.Praying;

    private ScheduleStep Employed(Person person, TownMap town, int day, double hour, ScheduleStep home)
    {
        bool sunday = day % 7 == 6;
        // Half the town has Saturday to itself, which is what fills the market.
        bool dayOff = sunday || (day + person.Id) % 7 == 5 || (day % 7 == 5 && Hash(person.Id, 0, 14) % 2 == 0);
        if (sunday && hour is >= 9 and < 11 && Hash(person.Id, 0, 11) % 3 == 0)
        {
            return new ScheduleStep(town.First(SiteKind.Church).Id, Activity.Praying);
        }

        double start = person.Role is Role.Worker or Role.Host or Role.Cook ? 7 : 8.5;
        if (!dayOff && person.Work >= 0 && hour >= start && hour < start + 9)
        {
            if (hour is >= 12 and < 13 && Hash(person.Id, day, 1) % 2 == 0)
            {
                return Hash(person.Id, day, 2) % 2 == 0
                    ? new ScheduleStep(town.First(SiteKind.Diner).Id, Activity.Eating)
                    : new ScheduleStep(town.First(SiteKind.TownSquare).Id, Activity.Eating);
            }

            return Work(person);
        }

        if (dayOff && hour is >= 10 and < 17)
        {
            return Pick(town, (int)hour % 4 < 2 ? leisure : errands, person.Id, day, (int)hour / 2, Activity.Relaxing);
        }

        if (hour is >= 17 and < 19)
        {
            return Hash(person.Id, day, 5) % 3 == 0 ? home : Pick(town, errands, person.Id, day, 6, Activity.Shopping);
        }

        if (hour is >= 19 and < 23)
        {
            // Friday and Saturday nights fill the bar and the club.
            bool revel = day % 7 is 4 or 5;
            return (Hash(person.Id, day, 8) % 6) switch
            {
                0 => new ScheduleStep(town.First(SiteKind.Bar).Id, Activity.Drinking),
                2 when revel => new ScheduleStep(town.First(SiteKind.Bar).Id, Activity.Drinking),
                3 when revel => new ScheduleStep(town.First(SiteKind.Nightclub).Id, Activity.Drinking),
                1 when hour < 21 => Pick(town, leisure, person.Id, day, 9, Activity.Relaxing),
                _ => home,
            };
        }

        return home;
    }

    private ScheduleStep Police(Person person, TownMap town, int day, double hour, ScheduleStep home)
    {
        // Three watches of eight hours; the first officers of each patrol while the others hold the desk.
        int watch = person.Id % 3;
        double start = 6 + (watch * 8);
        double into = (hour - start + 24) % 24;
        if (into >= 8)
        {
            return home;
        }

        if (person.Id % 9 < 6)
        {
            return Pick(town, rounds, person.Id, day, (int)(hour * 2), Activity.Patrolling);
        }

        return Work(person);
    }

    private ScheduleStep Drift(Person person, TownMap town, int day, int clock, ScheduleStep home)
        => (clock / 60.0) switch
        {
            >= 9 and < 19 => Pick(town, leisure, person.Id, day, clock / 150, Activity.Relaxing),
            >= 19 or < 1 => new ScheduleStep(town.First(SiteKind.Bar).Id, Activity.Drinking),
            _ => home,
        };

    private ScheduleStep Retire(Person person, TownMap town, int day, double hour, ScheduleStep home)
        => hour switch
        {
            >= 8 and < 10 => new ScheduleStep(town.First(SiteKind.Diner).Id, Activity.Eating),
            >= 10 and < 12 => Pick(town, leisure, person.Id, day, 1, Activity.Relaxing),
            >= 13 and < 15 => Pick(town, errands, person.Id, day, 2, Activity.Shopping),
            >= 15 and < 17 => Hash(person.Id, day, 3) % 2 == 0 ? new ScheduleStep(town.First(SiteKind.Church).Id, Activity.Praying) : new ScheduleStep(town.First(SiteKind.Cemetery).Id, Activity.Praying),
            >= 17 and < 19 => Pick(town, leisure, person.Id, day, 4, Activity.Relaxing),
            _ => home,
        };

    private ScheduleStep Work(Person person)
        => new(person.Work >= 0 ? person.Work : person.Home, Activity.Working);

    private ScheduleStep Pick(TownMap town, SiteKind[] kinds, int person, int day, int slot, Activity activity)
        => new(town.First(kinds[Hash(person, day, slot + 20) % (uint)kinds.Length]).Id, activity);

    private uint Hash(int a, int b, int c)
    {
        unchecked
        {
            uint h = ((uint)a * 374761393u) + ((uint)b * 668265263u) + ((uint)c * 2246822519u);
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }
    }
}
