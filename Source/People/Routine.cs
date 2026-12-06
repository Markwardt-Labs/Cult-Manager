namespace Markwardt.CultManager;

/// <summary>
/// Decides where somebody's daily life takes them within the stretch of the day they are in. It is repeatable:
/// the same person at the same time of the same day always answers the same.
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
internal sealed class Routine(ITimetable timetable) : IRoutine
{
    private readonly SiteKind[] lunches = [SiteKind.Diner, SiteKind.Cafe, SiteKind.BurgerBar, SiteKind.TownSquare];
    private readonly SiteKind[] rounds = [SiteKind.TownSquare, SiteKind.Park, SiteKind.Bank, SiteKind.Supermarket, SiteKind.Bar, SiteKind.School, SiteKind.GasStation, SiteKind.Warehouse, SiteKind.Cemetery, SiteKind.TownHall, SiteKind.Diner, SiteKind.Cinema, SiteKind.BurgerBar, SiteKind.Trailer, SiteKind.Mansion];
    // How long somebody stays with one pastime before thinking of another.
    private readonly double spell = 120;
    // Kept from one call to the next, since everybody with time to themselves is asked on every tick.
    private readonly List<(ScheduleStep Step, int Weight)> choices = [];

    /// <inheritdoc />
    public ScheduleStep Next(Person person, TownMap town, double minutes, int gathering, Sky sky)
    {
        int day = (int)Math.Floor(minutes / 1440);
        double hour = (minutes - (day * 1440)) / 60;
        Stretch stretch = timetable.At(person, minutes);
        // A park bench is no roof to share, so until there is one the faithful keep to their own.
        bool housed = person.IsFollower && !town.Sites[gathering].Type.Outdoor;
        int home = housed ? gathering : person.Home;
        if (person.IsFollower && stretch.Block is TimeBlock.Free or TimeBlock.Home && hour is >= 19 and < 21.5 && Hash(person.Id, day, 3) % 3 == 0)
        {
            return new ScheduleStep(gathering, Activity.Gathering);
        }

        return stretch.Block switch
        {
            TimeBlock.Sleep => Rest(person, town, home, Activity.Sleeping),
            TimeBlock.Home => Rest(person, town, home, Activity.AtHome),
            TimeBlock.Work => Job(person, town, stretch, day, hour, home),
            _ when housed => HomeLife(person, home, minutes, hour, sky),
            _ => Leisure(person, town, minutes, day, hour, sky),
        };
    }

    private ScheduleStep Job(Person person, TownMap town, Stretch stretch, int day, double hour, int home)
    {
        if (person.Work < 0)
        {
            return Rest(person, town, home, Activity.AtHome);
        }

        // Half the officers walk the town while the rest hold the desk.
        if (person.Role == Role.Officer && person.Id % 2 != 0)
        {
            if (town.Near(rounds[Hash(person.Id, day, (int)(hour * 2)) % (uint)rounds.Length], town.Sites[person.Work].Center) is Site beat)
            {
                return new ScheduleStep(beat.Id, Activity.Patrolling);
            }
        }

        if (person.Role == Role.Student)
        {
            return new ScheduleStep(person.Work, Activity.Studying);
        }

        // Half way through a shift, some step out for a bite.
        if (stretch.Into is >= 240 and < 285 && Hash(person.Id, day, 1) % 3 == 0)
        {
            List<Site> open = [.. lunches.Select(kind => town.Near(kind, town.Sites[person.Work].Center)).OfType<Site>().Where(site => site.Type.OpenAt((int)hour))];
            if (open.Count > 0)
            {
                Site spot = open[(int)(Hash(person.Id, day, 2) % (uint)open.Count)];
                return new ScheduleStep(spot.Id, Activity.Eating);
            }
        }

        if (person.Role == Role.Priest && hour is >= 12 and < 13 && town.Near(SiteKind.Cemetery, town.Sites[person.Work].Center) is Site graves)
        {
            return new ScheduleStep(graves.Id, Activity.Praying);
        }

        return new ScheduleStep(person.Work, Activity.Working);
    }

    // Somebody with no roof lies down, and lounges, on the ground in front of their own business.
    private ScheduleStep Rest(Person person, TownMap town, int home, Activity activity)
        => home >= 0 ? new ScheduleStep(home, activity) : new ScheduleStep(town.Roost(person).Id, activity == Activity.AtHome ? Activity.Relaxing : activity, true);

    private ScheduleStep Leisure(Person person, TownMap town, double minutes, int day, double hour, Sky sky)
    {
        Vector2 around = person.Home >= 0 ? town.Sites[person.Home].Center : town.Roost(person).Center;
        // The Saturday market draws half of whoever is free.
        if (sky != Sky.Rain && day % 7 == 5 && hour is >= 9 and < 15 && Hash(person.Id, day, 12) % 2 == 0)
        {
            return new ScheduleStep(town.Near(SiteKind.TownSquare, around)!.Id, Activity.Shopping);
        }

        choices.Clear();
        int total = 0;
        foreach ((SiteKind kind, Activity activity, int weight) in Pastimes(person, day, (int)hour))
        {
            // Nobody idles out of doors in the rain, and nobody goes where the door is locked.
            if (weight > 0 && town.Near(kind, around) is Site site && site.Type.OpenAt((int)hour) && (sky != Sky.Rain || !site.Type.Outdoor))
            {
                choices.Add((new ScheduleStep(site.Id, activity), weight));
                total += weight;
            }
        }

        // Whoever is up late and is not old enough to mind would sooner be out than home.
        int home = hour is >= 21 or < 3 && person.Role != Role.Retiree ? 2 : hour is >= 23 or < 7 ? 6 : 5;
        choices.Add((Rest(person, town, person.Home, Activity.AtHome), home));
        total += home;

        return Choose(person, minutes, total);
    }

    // The faithful spend their own time under the cult's roof or just outside it.
    private ScheduleStep HomeLife(Person person, int home, double minutes, double hour, Sky sky)
    {
        bool meal = hour is >= 7 and < 10 or >= 12 and < 14 or >= 18 and < 20;
        // Nothing is done out of doors in the rain or the dark.
        bool fair = sky != Sky.Rain && hour is >= 7 and < 20;
        choices.Clear();
        choices.Add((new ScheduleStep(home, Activity.AtHome), 3));
        choices.Add((new ScheduleStep(home, Activity.Eating), meal ? 4 : 1));
        choices.Add((new ScheduleStep(home, Activity.Praying), 2));
        choices.Add((new ScheduleStep(home, Activity.Chores), 2));
        if (fair)
        {
            choices.Add((new ScheduleStep(home, Activity.Chores, true), 5));
            choices.Add((new ScheduleStep(home, Activity.Relaxing, true), 4));
            choices.Add((new ScheduleStep(home, Activity.Praying, true), 2));
        }

        return Choose(person, minutes, choices.Sum(choice => choice.Weight));
    }

    private ScheduleStep Choose(Person person, double minutes, int total)
    {
        // Each changes their mind at their own moments, so the town does not move all at once.
        int turn = (int)((minutes + (Hash(person.Id, 0, 15) % 120)) / spell);
        int roll = (int)(Hash(person.Id, turn, 16) % (uint)total);
        foreach ((ScheduleStep step, int weight) in choices)
        {
            roll -= weight;
            if (roll < 0)
            {
                return step;
            }
        }

        return choices[^1].Step;
    }

    // What somebody might do with an hour of their own, and how much they are inclined to.
    private IEnumerable<(SiteKind Kind, Activity Activity, int Weight)> Pastimes(Person person, int day, int hour)
    {
        bool night = hour is >= 22 or < 6;
        bool meal = hour is >= 7 and < 10 or >= 12 and < 14 or >= 18 and < 20;
        bool revel = day % 7 is 4 or 5;
        bool young = person.Role == Role.Student;
        bool old = person.Role == Role.Retiree;
        bool rough = person.Role == Role.Drifter;
        yield return (SiteKind.Park, Activity.Relaxing, night ? 2 : rough ? 9 : 4);
        yield return (SiteKind.TownSquare, Activity.Relaxing, night ? 2 : rough ? 8 : 5);
        yield return (SiteKind.Diner, Activity.Eating, meal ? 5 : 2);
        yield return (SiteKind.Cafe, Activity.Drinking, hour < 11 ? 5 : 2);
        yield return (SiteKind.BurgerBar, Activity.Eating, night ? 5 : meal ? 3 : 1);
        bool late = hour is >= 21 or < 3;
        yield return (SiteKind.Bar, Activity.Drinking, hour is >= 6 and < 17 ? 0 : late ? (revel ? 12 : 8) + (rough ? 4 : 0) : (revel ? 6 : 3) + (rough ? 3 : 0));
        yield return (SiteKind.Nightclub, Activity.Drinking, old ? 0 : late ? (young ? 14 : 8) + (revel ? 5 : 0) : (young ? 8 : 3) + (revel ? 3 : 0));
        yield return (SiteKind.Cinema, Activity.Relaxing, rough ? 0 : 3);
        yield return (SiteKind.Gym, Activity.Relaxing, old || rough ? 0 : person.Role is Role.Officer or Role.Firefighter || young ? 4 : 2);
        yield return (SiteKind.Library, Activity.Relaxing, young || person.Role == Role.Teacher ? 4 : 2);
        yield return (SiteKind.Supermarket, Activity.Shopping, 4);
        yield return (SiteKind.Convenience, Activity.Shopping, night ? 4 : 2);
        yield return (SiteKind.GasStation, Activity.Shopping, night ? 2 : 1);
        yield return (SiteKind.Hardware, Activity.Shopping, young || rough ? 0 : 1);
        yield return (SiteKind.Bank, Activity.Shopping, young || rough ? 0 : 1);
        yield return (SiteKind.PostOffice, Activity.Shopping, 1);
        yield return (SiteKind.Laundromat, Activity.Shopping, person.Wealth <= 2 ? 2 : 0);
        yield return (SiteKind.PawnShop, Activity.Shopping, person.Wealth <= 2 ? 1 : 0);
        yield return (SiteKind.Church, Activity.Praying, day % 7 == 6 && hour < 12 ? 10 : old ? 3 : 1);
        yield return (SiteKind.Cemetery, Activity.Praying, night ? 0 : old ? 2 : 0);
        // Errands that take somebody into the places that sell nothing over the counter.
        yield return (SiteKind.Clinic, Activity.Visiting, old ? 3 : 1);
        yield return (SiteKind.TownHall, Activity.Visiting, young ? 0 : 2);
        yield return (SiteKind.PoliceStation, Activity.Visiting, young || rough ? 0 : 1);
        yield return (SiteKind.Newspaper, Activity.Visiting, young || rough ? 0 : 1);
        yield return (SiteKind.PrintShop, Activity.Shopping, rough ? 0 : 1);
        yield return (SiteKind.AutoShop, Activity.Visiting, young || rough || old ? 0 : 1);
    }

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
