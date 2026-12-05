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
    private readonly int retirees = 36;
    private readonly int wealthyRetirees = 12;
    private readonly int drifters = 18;
    private readonly SiteKind[] houses = [SiteKind.House1, SiteKind.House2, SiteKind.House3, SiteKind.House4];
    private readonly string[] firstNames =
    [
        "Ada", "Ben", "Cora", "Dale", "Edna", "Frank", "Gina", "Hank", "Iris", "Joel", "Kay", "Luis", "Mabel", "Nate", "Opal", "Pete",
        "Quinn", "Rosa", "Sam", "Tess", "Uma", "Vic", "Wanda", "Xavier", "Yara", "Zeke", "June", "Marcus", "Priya", "Owen", "Lena", "Omar",
        "Dolores", "Curtis", "Faye", "Gus", "Hazel", "Ivan", "Joan", "Kenji", "Lloyd", "Mina", "Noor", "Otis", "Pearl", "Rhett", "Sage", "Troy",
        "Alma", "Boyd", "Celia", "Dmitri", "Elena", "Felix", "Greta", "Hugo", "Imani", "Jorge", "Keisha", "Leon", "Marta", "Nils", "Olive", "Paolo",
        "Renee", "Silas", "Thea", "Ulises", "Vera", "Wade", "Ximena", "Yusuf",
    ];

    private readonly string[] lastNames =
    [
        "Alder", "Bishop", "Crane", "Dawes", "Ellery", "Frost", "Garza", "Huxley", "Ives", "Jarrett", "Kemp", "Larkin", "Marsh", "Norwood",
        "Orr", "Pike", "Quill", "Reyes", "Stroud", "Thorne", "Udall", "Voss", "Wicks", "Yoder",
    ];

    private readonly (SiteKind Site, Role Role, int Count)[] jobs =
    [
        (SiteKind.Motel, Role.Clerk, 2), (SiteKind.PoliceStation, Role.Officer, 12), (SiteKind.TownHall, Role.Mayor, 1), (SiteKind.TownHall, Role.Councillor, 4),
        (SiteKind.Church, Role.Priest, 1), (SiteKind.Diner, Role.Cook, 2), (SiteKind.Diner, Role.Clerk, 4), (SiteKind.Bar, Role.Bartender, 4),
        (SiteKind.Nightclub, Role.Bartender, 5), (SiteKind.Supermarket, Role.Clerk, 9), (SiteKind.Bank, Role.Banker, 3), (SiteKind.Library, Role.Librarian, 2),
        (SiteKind.RadioStation, Role.Host, 3), (SiteKind.Newspaper, Role.Reporter, 3), (SiteKind.Clinic, Role.Doctor, 1), (SiteKind.Clinic, Role.Nurse, 4),
        (SiteKind.School, Role.Teacher, 4), (SiteKind.School, Role.Student, 14), (SiteKind.GasStation, Role.Clerk, 4), (SiteKind.Convenience, Role.Clerk, 4),
        (SiteKind.Hardware, Role.Clerk, 3), (SiteKind.PrintShop, Role.Clerk, 2), (SiteKind.PawnShop, Role.Clerk, 2), (SiteKind.Laundromat, Role.Clerk, 2),
        (SiteKind.AutoShop, Role.Mechanic, 4), (SiteKind.PostOffice, Role.Postal, 4), (SiteKind.FireStation, Role.Firefighter, 6),
        (SiteKind.Warehouse, Role.Worker, 10), (SiteKind.Factory, Role.Worker, 16), (SiteKind.Cafe, Role.Cook, 1), (SiteKind.Cafe, Role.Clerk, 3),
        (SiteKind.BurgerBar, Role.Cook, 3), (SiteKind.BurgerBar, Role.Clerk, 5), (SiteKind.Cinema, Role.Clerk, 5), (SiteKind.Gym, Role.Clerk, 3),
    ];

    /// <inheritdoc />
    public List<Person> Populate(TownMap town, int seed)
    {
        Random random = new(seed + 1);
        Site park = town.Base(0);
        List<Person> people =
        [
            new() { Id = 0, Name = "The Prophet", Look = 16, Role = Role.Prophet, Home = park.Id, Susceptibility = 0, Skills = [3, 1, 1, 1], Loyalty = 100, Known = true },
        ];

        // Everybody who needs a bed, with their place in line among those who share a workplace.
        List<(Role Role, SiteKind? Work, int Index, int Wealth)> roster = [];
        foreach ((SiteKind site, Role role, int count) in jobs)
        {
            for (int i = 0; i < count; i++)
            {
                roster.Add((role, site, roster.Count(other => other.Work == site), WealthOf(role)));
            }
        }

        roster.AddRange(Enumerable.Range(0, retirees).Select(i => (Role.Retiree, (SiteKind?)null, i, i < wealthyRetirees ? 4 : WealthOf(Role.Retiree))));
        roster.AddRange(Enumerable.Range(0, drifters).Select(i => (Role.Drifter, (SiteKind?)null, i, WealthOf(Role.Drifter))));

        (Site Home, string Family)[] homes = HousePeople(roster, town, random);
        HashSet<string> used = [];
        for (int i = 0; i < roster.Count; i++)
        {
            Add(homes[i], roster[i]);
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
            SiteKind.Cafe, SiteKind.BurgerBar, SiteKind.Cinema, SiteKind.Gym,
        ];
        foreach (SiteKind kind in headed)
        {
            int site = town.First(kind).Id;
            if (people.FirstOrDefault(person => person.Work == site && person.Role != Role.Student && person.Owns < 0) is Person head)
            {
                head.Owns = site;
            }
        }

        return people;

        void Add((Site Home, string Family) bed, (Role Role, SiteKind? Work, int Index, int Wealth) entry)
        {
            string name;
            do
            {
                name = $"{firstNames[random.Next(firstNames.Length)]} {bed.Family}";
            }
            while (!used.Add(name));

            Site? work = entry.Work is SiteKind kind ? town.First(kind) : null;
            Person person = new()
            {
                Id = people.Count,
                Name = name,
                Role = entry.Role,
                Home = bed.Home.Id,
                Work = work?.Id ?? -1,
                Look = LookOf(entry.Role, random),
                Susceptibility = SusceptibilityOf(entry.Role, random),
                Wealth = entry.Wealth,
                Skills = SkillsOf(entry.Role, random),
                At = bed.Home.Id,
                Goal = bed.Home.Id,
                Position = bed.Home.Entrance.Center,
            };
            Schedule(person, work?.Type, entry.Index, random);
            people.Add(person);
        }
    }

    // Deals out beds by means: manors to the wealthy, tents to drifters, trailers and flats to the rest of the poor.
    private (Site Home, string Family)[] HousePeople(List<(Role Role, SiteKind? Work, int Index, int Wealth)> roster, TownMap town, Random random)
    {
        List<(Site Home, string Family)> free = [];
        foreach (Site home in town.Sites.Where(site => site.Type.Residents > 0))
        {
            // A household in a house shares its name; everywhere else each has their own.
            string? family = houses.Contains(home.Kind) || home.Kind == SiteKind.Mansion ? home.Name.Split(' ')[0] : null;
            for (int i = 0; i < home.Type.Residents; i++)
            {
                free.Add((home, family ?? lastNames[random.Next(lastNames.Length)]));
            }
        }

        free = [.. free.OrderBy(_ => random.Next())];
        (Site Home, string Family)[] dealt = new (Site, string)[roster.Count];
        foreach (int i in Enumerable.Range(0, roster.Count).OrderBy(i => Class(roster[i])))
        {
            SiteKind[] wanted = Class(roster[i]) switch
            {
                0 => [SiteKind.Mansion, .. houses],
                1 => [SiteKind.Tent, SiteKind.Motel, SiteKind.Trailer],
                2 => [SiteKind.Apartments, SiteKind.Motel, SiteKind.Trailer, .. houses],
                3 => [.. houses, SiteKind.Apartments, SiteKind.Trailer],
                _ => [SiteKind.Trailer, SiteKind.Apartments, .. houses, SiteKind.Motel],
            };
            // The houses are one kind of home between them, taken as they come.
            int bed = wanted
                .Select(kind => free.FindIndex(spot => houses.Contains(kind) ? houses.Contains(spot.Home.Kind) : spot.Home.Kind == kind))
                .First(found => found >= 0);
            dealt[i] = free[bed];
            free.RemoveAt(bed);
        }

        return dealt;

        int Class((Role Role, SiteKind? Work, int Index, int Wealth) entry)
            => entry.Wealth >= 4 ? 0 : entry.Role == Role.Drifter ? 1 : entry.Role == Role.Student ? 2 : entry.Wealth == 3 ? 3 : 4;
    }

    // Sets the hours somebody keeps: those of their shift, or their own without a job.
    private void Schedule(Person person, SiteType? place, int index, Random random)
    {
        if (place is null)
        {
            // A few drifters live by night.
            bool owl = person.Role == Role.Drifter && index % 4 == 3;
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

    private int LookOf(Role role, Random random)
        => role switch
        {
            Role.Retiree => 8,
            Role.Student => 9,
            Role.Clerk or Role.Cook or Role.Bartender => 10,
            Role.Officer => 11,
            Role.Priest => 12,
            Role.Mayor or Role.Councillor or Role.Banker => 13,
            Role.Doctor or Role.Nurse => 14,
            Role.Worker or Role.Mechanic => 15,
            _ => random.Next(8),
        };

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
