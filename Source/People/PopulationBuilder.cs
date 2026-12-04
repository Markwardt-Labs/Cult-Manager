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
    private readonly string[] firstNames =
    [
        "Ada", "Ben", "Cora", "Dale", "Edna", "Frank", "Gina", "Hank", "Iris", "Joel", "Kay", "Luis", "Mabel", "Nate", "Opal", "Pete",
        "Quinn", "Rosa", "Sam", "Tess", "Uma", "Vic", "Wanda", "Xavier", "Yara", "Zeke", "June", "Marcus", "Priya", "Owen", "Lena", "Omar",
        "Dolores", "Curtis", "Faye", "Gus", "Hazel", "Ivan", "Joan", "Kenji", "Lloyd", "Mina", "Noor", "Otis", "Pearl", "Rhett", "Sage", "Troy",
    ];

    private readonly string[] lastNames =
    [
        "Alder", "Bishop", "Crane", "Dawes", "Ellery", "Frost", "Garza", "Huxley", "Ives", "Jarrett", "Kemp", "Larkin", "Marsh", "Norwood",
        "Orr", "Pike", "Quill", "Reyes", "Stroud", "Thorne", "Udall", "Voss", "Wicks", "Yoder",
    ];

    private readonly (SiteKind Site, Role Role, int Count)[] jobs =
    [
        (SiteKind.Motel, Role.Clerk, 1), (SiteKind.PoliceStation, Role.Officer, 9), (SiteKind.TownHall, Role.Mayor, 1), (SiteKind.TownHall, Role.Councillor, 4),
        (SiteKind.Church, Role.Priest, 1), (SiteKind.Diner, Role.Cook, 1), (SiteKind.Diner, Role.Clerk, 2), (SiteKind.Bar, Role.Bartender, 2),
        (SiteKind.Nightclub, Role.Bartender, 2), (SiteKind.Supermarket, Role.Clerk, 5), (SiteKind.Bank, Role.Banker, 3), (SiteKind.Library, Role.Librarian, 2),
        (SiteKind.RadioStation, Role.Host, 2), (SiteKind.Newspaper, Role.Reporter, 3), (SiteKind.Clinic, Role.Doctor, 1), (SiteKind.Clinic, Role.Nurse, 2),
        (SiteKind.School, Role.Teacher, 4), (SiteKind.School, Role.Student, 9), (SiteKind.GasStation, Role.Clerk, 2), (SiteKind.Convenience, Role.Clerk, 2),
        (SiteKind.Hardware, Role.Clerk, 2), (SiteKind.PrintShop, Role.Clerk, 2), (SiteKind.PawnShop, Role.Clerk, 1), (SiteKind.Laundromat, Role.Clerk, 1),
        (SiteKind.AutoShop, Role.Mechanic, 3), (SiteKind.PostOffice, Role.Postal, 3), (SiteKind.FireStation, Role.Firefighter, 3),
        (SiteKind.Warehouse, Role.Worker, 5), (SiteKind.Factory, Role.Worker, 9),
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

        List<(Site Home, string Family)> beds = [];
        List<Site> homes = [.. town.Sites.Where(site => site.Type.Residents > 0)];
        foreach (Site home in homes)
        {
            string family = home.Name.Split(' ')[0];
            for (int i = 0; i < home.Type.Residents; i++)
            {
                beds.Add((home, home.Kind is SiteKind.Apartments or SiteKind.Motel ? lastNames[random.Next(lastNames.Length)] : family));
            }
        }

        // Drifters sleep at the motel; everybody else is dealt a bed at random.
        List<(Site Home, string Family)> motel = [.. beds.Where(bed => bed.Home.Kind == SiteKind.Motel)];
        List<(Site Home, string Family)> rest = [.. beds.Where(bed => bed.Home.Kind != SiteKind.Motel).OrderBy(_ => random.Next())];
        List<(SiteKind? Site, Role Role)> roles = [.. jobs.SelectMany(job => Enumerable.Repeat(((SiteKind?)job.Site, job.Role), job.Count))];
        while (roles.Count < rest.Count)
        {
            roles.Add((null, Role.Retiree));
        }

        HashSet<string> used = [];
        for (int i = 0; i < rest.Count; i++)
        {
            Add(rest[i], roles[i].Role, roles[i].Site);
        }

        // If the town ran short of beds the last jobs would go unfilled, so their holders board at the motel.
        int boarders = Math.Max(0, roles.Count - rest.Count);
        for (int i = 0; i < motel.Count; i++)
        {
            if (i < boarders)
            {
                Add(motel[i], roles[rest.Count + i].Role, roles[rest.Count + i].Site);
            }
            else
            {
                Add(motel[i], Role.Drifter, null);
            }
        }

        // A few lost souls are always there for the taking, so a new cult can find its first member.
        foreach (Person person in people.Where(person => person.Role is Role.Drifter or Role.Retiree).Take(4))
        {
            person.Susceptibility = 1.6;
        }

        // Each business and organization has one person at its head; winning them wins the place.
        SiteKind[] headed =
        [
            SiteKind.TownHall, SiteKind.PoliceStation, SiteKind.Church, SiteKind.Motel, SiteKind.Diner, SiteKind.Supermarket, SiteKind.GasStation, SiteKind.Bar,
            SiteKind.Laundromat, SiteKind.PawnShop, SiteKind.Hardware, SiteKind.Convenience, SiteKind.Bank, SiteKind.PrintShop, SiteKind.AutoShop, SiteKind.Nightclub,
            SiteKind.Library, SiteKind.Clinic, SiteKind.PostOffice, SiteKind.RadioStation, SiteKind.Newspaper, SiteKind.Warehouse, SiteKind.Factory,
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

        void Add((Site Home, string Family) bed, Role role, SiteKind? work)
        {
            string name;
            do
            {
                name = $"{firstNames[random.Next(firstNames.Length)]} {bed.Family}";
            }
            while (!used.Add(name));

            Person person = new()
            {
                Id = people.Count,
                Name = name,
                Role = role,
                Home = bed.Home.Id,
                Work = work is SiteKind kind ? town.First(kind).Id : -1,
                Look = LookOf(role, random),
                Susceptibility = SusceptibilityOf(role, random),
                Wealth = WealthOf(role),
                Skills = SkillsOf(role, random),
                At = bed.Home.Id,
                Goal = bed.Home.Id,
                Position = bed.Home.Entrance.Center,
            };
            people.Add(person);
        }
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
