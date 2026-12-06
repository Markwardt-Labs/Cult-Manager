namespace Markwardt.CultManager;

/// <summary>
/// Fills a new town with people who have homes, jobs and names.
/// </summary>
internal interface IPopulationBuilder
{
    /// <summary>
    /// Creates the inhabitants. The prophet comes first.
    /// </summary>
    /// <param name="town">The town.</param>
    /// <param name="seed">The seed.</param>
    /// <returns>Everybody, indexed by identifier.</returns>
    List<Person> Populate(TownMap town, int seed);
}

/// <inheritdoc />
internal sealed class PopulationBuilder : IPopulationBuilder
{
    private readonly int retirees = 56;
    private readonly int wealthyRetirees = 22;
    private readonly int drifters = 8;
    private readonly int cityDrifters = 160;
    private readonly SiteKind[] houses = [SiteKind.House1, SiteKind.House2, SiteKind.House3, SiteKind.House4];
    private readonly string[] firstNames =
    [
        "Ada", "Ben", "Cora", "Dale", "Edna", "Frank", "Gina", "Hank", "Iris", "Joel", "Kay", "Luis", "Mabel", "Nate", "Opal", "Pete",
        "Quinn", "Rosa", "Sam", "Tess", "Uma", "Vic", "Wanda", "Xavier", "Yara", "Zeke", "June", "Marcus", "Priya", "Owen", "Lena", "Omar",
        "Dolores", "Curtis", "Faye", "Gus", "Hazel", "Ivan", "Joan", "Kenji", "Lloyd", "Mina", "Noor", "Otis", "Pearl", "Rhett", "Sage", "Troy",
        "Alma", "Boyd", "Celia", "Dmitri", "Elena", "Felix", "Greta", "Hugo", "Imani", "Jorge", "Keisha", "Leon", "Marta", "Nils", "Olive", "Paolo",
        "Renee", "Silas", "Thea", "Ulises", "Vera", "Wade", "Ximena", "Yusuf",
    ];

    private readonly HashSet<string> womenNames =
    [
        "Ada", "Cora", "Edna", "Gina", "Iris", "Kay", "Mabel", "Opal", "Quinn", "Rosa", "Tess", "Uma", "Wanda", "Yara", "June", "Priya", "Lena",
        "Dolores", "Faye", "Hazel", "Joan", "Mina", "Noor", "Pearl", "Sage", "Alma", "Celia", "Elena", "Greta", "Imani", "Keisha", "Marta", "Olive",
        "Renee", "Thea", "Vera", "Ximena",
    ];

    private readonly string[] lastNames =
    [
        "Alder", "Bishop", "Crane", "Dawes", "Ellery", "Frost", "Garza", "Huxley", "Ives", "Jarrett", "Kemp", "Larkin", "Marsh", "Norwood",
        "Orr", "Pike", "Quill", "Reyes", "Stroud", "Thorne", "Udall", "Voss", "Wicks", "Yoder",
    ];

    private readonly (SiteKind Site, Role Role, int Count)[] jobs =
    [
        (SiteKind.Motel, Role.Clerk, 3), (SiteKind.PoliceStation, Role.Officer, 18), (SiteKind.TownHall, Role.Mayor, 1), (SiteKind.TownHall, Role.Councillor, 4),
        (SiteKind.TownHall, Role.Clerk, 8), (SiteKind.Church, Role.Priest, 1), (SiteKind.Diner, Role.Cook, 4), (SiteKind.Diner, Role.Clerk, 6), (SiteKind.Bar, Role.Bartender, 7),
        (SiteKind.Nightclub, Role.Bartender, 9), (SiteKind.Supermarket, Role.Clerk, 18), (SiteKind.Bank, Role.Banker, 6), (SiteKind.Library, Role.Librarian, 4),
        (SiteKind.RadioStation, Role.Host, 5), (SiteKind.Newspaper, Role.Reporter, 8), (SiteKind.Clinic, Role.Doctor, 3), (SiteKind.Clinic, Role.Nurse, 9),
        (SiteKind.School, Role.Teacher, 8), (SiteKind.School, Role.Student, 34), (SiteKind.GasStation, Role.Clerk, 5), (SiteKind.Convenience, Role.Clerk, 5),
        (SiteKind.Hardware, Role.Clerk, 6), (SiteKind.PrintShop, Role.Clerk, 5), (SiteKind.PawnShop, Role.Clerk, 4), (SiteKind.Laundromat, Role.Clerk, 3),
        (SiteKind.AutoShop, Role.Mechanic, 9), (SiteKind.PostOffice, Role.Postal, 8), (SiteKind.FireStation, Role.Firefighter, 10),
        (SiteKind.Warehouse, Role.Worker, 22), (SiteKind.Factory, Role.Worker, 36), (SiteKind.Cafe, Role.Cook, 2), (SiteKind.Cafe, Role.Clerk, 5),
        (SiteKind.BurgerBar, Role.Cook, 5), (SiteKind.BurgerBar, Role.Clerk, 8), (SiteKind.Cinema, Role.Clerk, 7), (SiteKind.Gym, Role.Clerk, 5),
    ];

    /// <inheritdoc />
    public List<Person> Populate(TownMap town, int seed)
    {
        Random random = new(seed + 1);
        // Faces are drawn apart from everything else, so that they change nothing but how people look.
        Random faces = new(seed + 11);
        Site park = town.Base(0);
        List<Person> people =
        [
            new() { Id = 0, Name = "The Prophet", Look = 16, Role = Role.Prophet, Home = park.Id, Susceptibility = 0, Skills = [3, 1, 1, 1], Loyalty = 100, Known = true },
        ];

        // Everybody who needs a bed, with their place in line among those who share a workplace. A large map has
        // many of a kind of place, each with a staff of its own.
        bool city = town.Quarters.Count > 0;
        List<(Role Role, SiteKind? Work, int Index, int Wealth)> roster = [];
        List<Site?> workplaces = [];
        foreach ((SiteKind site, Role role, int count) in jobs)
        {
            foreach (Site place in city ? town.AllOf(site) : [town.First(site)])
            {
                int staff = count * (city && role != Role.Mayor ? place.Type.Staffing : 1);
                for (int i = 0; i < staff; i++)
                {
                    roster.Add((role, site, workplaces.Count(other => other == place), WealthOf(role)));
                    workplaces.Add(place);
                }
            }
        }

        int retired = city ? retirees * 3 : retirees;
        int wealthy = city ? wealthyRetirees * 3 : wealthyRetirees;
        int drifting = city ? cityDrifters : drifters;
        roster.AddRange(Enumerable.Range(0, retired).Select(i => (Role.Retiree, (SiteKind?)null, i, i < wealthy ? 4 : WealthOf(Role.Retiree))));
        roster.AddRange(Enumerable.Range(0, drifting).Select(i => (Role.Drifter, (SiteKind?)null, i, WealthOf(Role.Drifter))));
        workplaces.AddRange(Enumerable.Repeat<Site?>(null, retired + drifting));

        (Site? Home, string Family, int Partner)[] homes = HousePeople(roster, town, random);
        HashSet<string> used = [];
        for (int i = 0; i < roster.Count; i++)
        {
            Add((homes[i].Home, homes[i].Family), roster[i], workplaces[i]);
        }

        for (int i = 0; i < roster.Count; i++)
        {
            // The prophet is first, so everybody's identifier is one past their place on the roster.
            people[i + 1].Spouse = homes[i].Partner < 0 ? -1 : homes[i].Partner + 1;
        }

        // A few lost souls are always there for the taking, so a new cult can find its first member.
        foreach (Person person in people.Where(person => person.Role == Role.Drifter).Take(3).Concat(people.Where(person => person.Role == Role.Retiree && person.Wealth <= 2).Take(3)))
        {
            person.Susceptibility = 1.6;
        }

        // Each business and organization has one person at its head; winning them wins the place.
        SiteKind[] headed =
        [
            SiteKind.TownHall, SiteKind.PoliceStation, SiteKind.Church, SiteKind.Motel, SiteKind.Diner, SiteKind.Supermarket, SiteKind.GasStation, SiteKind.Bar,
            SiteKind.Laundromat, SiteKind.PawnShop, SiteKind.Hardware, SiteKind.Convenience, SiteKind.Bank, SiteKind.PrintShop, SiteKind.AutoShop, SiteKind.Nightclub,
            SiteKind.Library, SiteKind.Clinic, SiteKind.PostOffice, SiteKind.RadioStation, SiteKind.Newspaper, SiteKind.Warehouse, SiteKind.Factory,
            SiteKind.Cafe, SiteKind.BurgerBar, SiteKind.Cinema, SiteKind.Gym, SiteKind.School, SiteKind.FireStation,
        ];
        foreach (SiteKind kind in headed)
        {
            foreach (Site place in city ? town.AllOf(kind) : [town.First(kind)])
            {
                if (people.FirstOrDefault(person => person.Work == place.Id && person.Role != Role.Student && person.Owns < 0) is Person head)
                {
                    head.Owns = place.Id;
                }
            }
        }

        return people;

        void Add((Site? Home, string Family) bed, (Role Role, SiteKind? Work, int Index, int Wealth) entry, Site? work)
        {
            string name;
            int tries = 0;
            do
            {
                name = $"{firstNames[random.Next(firstNames.Length)]} {bed.Family}";
                name = tries++ > 100 ? $"{name} {used.Count}" : name;
            }
            while (!used.Add(name));

            Person person = new()
            {
                Id = people.Count,
                Name = name,
                Role = entry.Role,
                Home = bed.Home?.Id ?? -1,
                Work = work?.Id ?? -1,
                Look = LookOf(entry.Role, name.Split(' ')[0], faces),
                Susceptibility = SusceptibilityOf(entry.Role, random),
                Wealth = entry.Wealth,
                Skills = SkillsOf(entry.Role, random),
            };
            if (bed.Home is Site home)
            {
                (person.At, person.Goal, person.Position) = (home.Id, home.Id, home.Entrance.Center);
            }
            else
            {
                // Somebody with no roof starts where they will lie down, and takes their own spot on the ground at the first tick.
                Site roost = town.Roost(person);
                (person.At, person.Goal, person.Position, person.Outside) = (-1, -1, roost.Entrance.Center, true);
            }

            Schedule(person, work?.Type, entry.Index, random);
            people.Add(person);
        }
    }

    // Deals out rooms by means: manors to the wealthy, trailers and flats to the poor. Drifters get none and sleep
    // on the ground. A room with a double bed goes to a couple while there are two of a class to pair off, and those who
    // stay single are given beds of their own while any are left.
    private (Site? Home, string Family, int Partner)[] HousePeople(List<(Role Role, SiteKind? Work, int Index, int Wealth)> roster, TownMap town, Random random)
    {
        List<(Site Home, string Family, bool Double)> free = [];
        foreach (Site home in town.Sites.Where(site => site.Type.Residents > 0))
        {
            // A household in a house shares its name; everywhere else each room has its own.
            string? family = (houses.Contains(home.Kind) || home.Kind == SiteKind.Mansion) && !home.Type.Metropolitan ? home.Name.Split(' ')[0] : null;
            for (int i = 0; i < home.Type.Residents - home.Type.Doubles; i++)
            {
                free.Add((home, family ?? lastNames[random.Next(lastNames.Length)], i < home.Type.Doubles));
            }
        }

        free = [.. free.OrderBy(_ => random.Next())];
        (Site? Home, string Family, int Partner)[] dealt = new (Site?, string, int)[roster.Count];
        foreach (IGrouping<int, int> sharing in Enumerable.Range(0, roster.Count).GroupBy(i => Class(roster[i])).OrderBy(group => group.Key))
        {
            if (sharing.Key == 1)
            {
                foreach (int drifter in sharing)
                {
                    dealt[drifter] = (null, lastNames[random.Next(lastNames.Length)], -1);
                }

                continue;
            }

            // Shuffled, or couples would all be workmates.
            List<int> waiting = [.. sharing.OrderBy(_ => random.Next())];
            // Any bed in one group is taken before any in the next, so the wealthy have a manor even to themselves.
            SiteKind[][] wanted = sharing.Key switch
            {
                0 => [[SiteKind.Mansion], houses],
                2 => [[SiteKind.Apartments, SiteKind.Motel, SiteKind.Trailer, .. houses]],
                3 => [[.. houses, SiteKind.Apartments, SiteKind.Trailer, SiteKind.Motel]],
                _ => [[SiteKind.Trailer, SiteKind.Apartments, .. houses, SiteKind.Motel]],
            };
            while (waiting.Count > 0)
            {
                int one = waiting[0];
                waiting.RemoveAt(0);
                int other = Pairs(roster[one]) ? waiting.FindIndex(i => Pairs(roster[i])) : -1;
                if (free.Count == 0)
                {
                    free.AddRange(town.Sites.Where(site => site.Type.Residents > 0).Select(home => (home, home.Name.Split(' ')[0], false)));
                }

                int room = Find(wanted, other >= 0);
                (Site home, string family, bool twin) = free[room];
                free.RemoveAt(room);
                dealt[one] = (home, family, -1);
                if (twin && other >= 0)
                {
                    int two = waiting[other];
                    waiting.RemoveAt(other);
                    dealt[one].Partner = two;
                    dealt[two] = (home, family, one);
                }
            }
        }

        return dealt;

        // The houses are one kind of home between them, taken as they come.
        int Find(SiteKind[][] wanted, bool couple)
            => wanted
                .SelectMany(group => new[] { couple, !couple }
                    .SelectMany(twin => group.Select(kind => free.FindIndex(room => room.Double == twin && (houses.Contains(kind) ? houses.Contains(room.Home.Kind) : room.Home.Kind == kind)))))
                .Append(0)
                .First(found => found >= 0);

        // Students sleep on their own.
        bool Pairs((Role Role, SiteKind? Work, int Index, int Wealth) entry)
            => entry.Role != Role.Student;

        int Class((Role Role, SiteKind? Work, int Index, int Wealth) entry)
            => entry.Wealth >= 4 ? 0 : entry.Role == Role.Drifter ? 1 : entry.Role == Role.Student ? 2 : entry.Wealth == 3 ? 3 : 4;
    }

    // Sets the hours somebody keeps: those of their shift, or their own without a job.
    private void Schedule(Person person, SiteType? place, int index, Random random)
    {
        if (place is null)
        {
            // Half the drifters live by night.
            bool owl = person.Role == Role.Drifter && index % 2 == 1;
            person.Rises = owl ? (16 * 60) + random.Next(240) : (6 * 60) + random.Next(120);
            return;
        }

        int weekend = (1 << (int)Weekday.Saturday) | (1 << (int)Weekday.Sunday);
        int first = (index * 3) % 7;
        int rotating = (1 << first) | (1 << ((first + 1) % 7));
        bool around = place.Kind is SiteKind.Factory or SiteKind.Warehouse || person.Role == Role.Nurse || (place.OpenHour == 0 && place.CloseHour == 24);
        (int start, int length, int off) = person.Role switch
        {
            Role.Student or Role.Teacher => ((8 * 60) + 30, 390, weekend),
            Role.Mayor or Role.Councillor or Role.Banker or Role.Postal or Role.Doctor => (9 * 60, 480, weekend),
            // No rest on a Sunday.
            Role.Priest => (7 * 60, 480, 1 << (int)Weekday.Monday),
            _ when around => (new[] { 6, 14, 22 }[index % 3] * 60, 480, rotating),
            // The openers and the closers.
            _ => ((index % 2 == 0 ? place.OpenHour : (place.CloseHour + 16) % 24) * 60, 480, rotating),
        };
        person.ShiftStart = start;
        person.ShiftMinutes = length;
        person.DaysOff = off;
        // Early starters get up just before; late ones have a morning first.
        person.Rises = (start - (start is >= 5 * 60 and < 12 * 60 ? 90 : 240) + 1440) % 1440;
    }

    // The body, among the eight of their sex: the retired are the old ones, and everybody else is not.
    private int LookOf(Role role, string first, Random random)
    {
        int start = womenNames.Contains(first) ? 8 : 0;
        int old = start + 6;
        if (role == Role.Retiree)
        {
            return old;
        }

        int body = start + random.Next(7);
        return body >= old ? body + 1 : body;
    }

    private double SusceptibilityOf(Role role, Random random)
        => role switch
        {
            Role.Priest => 0.1,
            Role.Mayor => 0.15,
            Role.Councillor => 0.25,
            Role.Officer => 0.3,
            Role.Drifter => 1.3 + (random.NextDouble() * 0.3),
            Role.Retiree or Role.Student => 0.9 + (random.NextDouble() * 0.4),
            _ => 0.55 + (random.NextDouble() * 0.6),
        };

    private int WealthOf(Role role)
        => role switch
        {
            Role.Mayor or Role.Banker or Role.Doctor => 5,
            Role.Councillor or Role.Host => 4,
            Role.Teacher or Role.Officer or Role.Reporter or Role.Mechanic or Role.Nurse or Role.Firefighter => 3,
            Role.Drifter => 1,
            Role.Student => 1,
            _ => 2,
        };

    private int[] SkillsOf(Role role, Random random)
    {
        int[] skills = [1 + random.Next(2), 1 + random.Next(2), 1 + random.Next(2), 1];
        (Skill Skill, int Bonus)[] talents = role switch
        {
            Role.Clerk or Role.Cook => [(Skill.Charm, 1)],
            Role.Bartender or Role.Host => [(Skill.Charm, 2)],
            Role.Reporter => [(Skill.Charm, 2), (Skill.Stealth, 1)],
            Role.Officer => [(Skill.Muscle, 3), (Skill.Stealth, 1)],
            Role.Worker or Role.Firefighter => [(Skill.Muscle, 2)],
            Role.Mechanic => [(Skill.Muscle, 1), (Skill.Stealth, 2)],
            Role.Drifter => [(Skill.Stealth, 2)],
            Role.Postal => [(Skill.Stealth, 1)],
            Role.Banker => [(Skill.Stealth, 2), (Skill.Charm, 1)],
            Role.Librarian => [(Skill.Occult, 3)],
            Role.Teacher or Role.Student => [(Skill.Occult, 1), (Skill.Charm, 1)],
            Role.Priest => [(Skill.Occult, 3), (Skill.Charm, 2)],
            Role.Mayor or Role.Councillor => [(Skill.Charm, 3)],
            Role.Doctor or Role.Nurse => [(Skill.Occult, 1)],
            _ => [],
        };
        foreach ((Skill skill, int bonus) in talents)
        {
            skills[(int)skill] += bonus;
        }

        return skills;
    }
}
