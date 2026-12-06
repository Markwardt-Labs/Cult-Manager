namespace Markwardt.CultManager;

/// <summary>
/// What people have on, which follows what they are doing. It is worked out as it is asked for, so nothing of
/// it is saved, and it changes nothing but how they look. The prophet's dress marks how far the cult has come
/// and does not change with the hour.
/// </summary>
internal interface IWardrobe
{
    /// <summary>
    /// Gets what somebody is dressed for just now.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The outfit.</returns>
    Outfit Wearing(Person person);

    /// <summary>
    /// Gets the appearance on the people sheet to draw somebody with just now.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The appearance.</returns>
    int Look(Person person);

    /// <summary>
    /// Gets the appearance on the people sheet somebody of the cult goes into a fight in.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The appearance.</returns>
    int Fighting(Person person);

    /// <summary>
    /// Gets the appearance on the people sheet for somebody's likeness: their face in their own clothes.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The appearance.</returns>
    int Portrait(Person person);

    /// <summary>
    /// Gets the appearance on the people sheet of one of the police, who differ only in build.
    /// </summary>
    /// <param name="number">Which of them, counting from zero.</param>
    /// <returns>The appearance.</returns>
    int Police(int number);

    /// <summary>
    /// Gets the look of one of the other side in a fight.
    /// </summary>
    /// <param name="cause">Who is fought.</param>
    /// <param name="subject">The rival fought, or -1.</param>
    /// <param name="number">Their place in the line.</param>
    /// <returns>The row of the people sheet.</returns>
    int Foe(SkirmishCause cause, int subject, int number);

    /// <summary>
    /// Gets the shade somebody is drawn in, a little different for each so that two in the same clothes are not
    /// quite alike. It only ever darkens, and leaves the prophet as drawn.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The colour to draw them in.</returns>
    Color Tint(Person person);
}

/// <inheritdoc />
internal sealed class Wardrobe(IGameSession session, ITimetable timetable) : IWardrobe
{
    // The rows of the people sheet, which its generator draws in this order. The first sixteen are bodies in their
    // own clothes: eight men, then eight women.
    private readonly int faces = 16;
    private readonly int palettes = 3;
    // The second and third sets of everyday clothes, then each outfit for every body.
    private readonly int everyday = 44;
    private readonly int home = 76;
    private readonly int night = 92;
    private readonly int sport = 108;
    private readonly int robe = 124;
    private readonly int armband = 140;
    private readonly int jail = 188;
    private readonly int trades = 204;
    private readonly int[] policemen = [0, 1, 3, 9, 5, 10, 7, 12];
    // The appearances a member is left with once put into robes: hooded, and then banded.
    private readonly int hooded = 19;
    private readonly int banded = 20;

    /// <inheritdoc />
    public Outfit Wearing(Person person)
    {
        double now = session.State.Minutes;
        if (person.JailedUntil > now)
        {
            return Outfit.Jail;
        }

        bool rites = person.Activity == Activity.Gathering || (person.Activity == Activity.Mission && person.Doing == DutyKind.Rite);
        if (person.Look == hooded || (person.IsFollower && rites && session.State.Cult.Relics.Contains(Relic.BlackCodex)))
        {
            return Outfit.Robe;
        }

        Outfit casual = person.Look == banded ? Outfit.Armband : Outfit.Street;
        if (person.Mission != 0)
        {
            return casual;
        }

        // Home clothes, pyjamas and gym kit are for being indoors there, never for the way to it.
        Site? inside = person.At >= 0 && !person.IsMoving ? session.Town.Sites[person.At] : null;
        if (inside is not null && person.At == session.Town.Lodging(person, session.State.Cult.SanctumLevel) && !inside.Type.Outdoor && !person.Outside)
        {
            if (person.Activity is Activity.Sleeping or Activity.Recovering)
            {
                return Outfit.Night;
            }

            if (person.Activity == Activity.AtHome)
            {
                return Outfit.Home;
            }
        }

        // Lunch in the middle of a shift is eaten in working clothes.
        if (person.Activity is Activity.Working or Activity.Patrolling or Activity.Studying
            || (person.Activity is Activity.Eating or Activity.Praying && person.Work >= 0 && timetable.At(person, now).Block == TimeBlock.Work))
        {
            return Outfit.Work;
        }

        return inside?.Kind == SiteKind.Gym && person.Activity == Activity.Relaxing ? Outfit.Sport : casual;
    }

    /// <inheritdoc />
    public int Look(Person person)
        => Row(person, Wearing(person));

    /// <inheritdoc />
    public int Fighting(Person person)
        => Row(person, session.State.Cult.Relics.Contains(Relic.BlackCodex) ? Outfit.Robe : person.Look == banded ? Outfit.Armband : Outfit.Street);

    /// <inheritdoc />
    public int Portrait(Person person)
        => Row(person, Outfit.Street);

    /// <inheritdoc />
    public int Police(int number)
        => trades + ((Trade(Role.Officer) ?? 0) * faces) + policemen[number % policemen.Length];

    /// <inheritdoc />
    public int Foe(SkirmishCause cause, int subject, int number)
        => cause switch
        {
            // Each rival wears one of the three armbands, in its own colour.
            SkirmishCause.Turf or SkirmishCause.Assault or SkirmishCause.Defence => armband + ((Math.Max(subject, 0) % palettes) * faces) + ((number * 5) % faces),
            SkirmishCause.Purge => trades + ((Trade(Role.Priest) ?? 0) * faces) + ((number * 3) % faces),
            _ => Police(number),
        };

    /// <inheritdoc />
    public Color Tint(Person person)
    {
        if (person.IsProphet)
        {
            return Colors.White;
        }

        // Each channel by a prime of its own, so that the three do not move together.
        float Shade(int prime)
            => 1f - ((person.Id * prime % 13) * 0.0125f);

        return new Color(Shade(7), Shade(11), Shade(5));
    }

    private int Row(Person person, Outfit outfit)
    {
        int face = person.Face;
        if (person.IsProphet || face >= faces)
        {
            return person.Look;
        }

        int palette = person.Id % palettes;
        int own = palette == 0 ? face : everyday + ((palette - 1) * faces) + face;
        return outfit switch
        {
            Outfit.Work => Trade(person.Role) is int trade ? trades + (trade * faces) + face : own,
            Outfit.Home => home + face,
            Outfit.Night => night + face,
            Outfit.Sport => sport + face,
            Outfit.Robe => robe + face,
            Outfit.Armband => armband + (palette * faces) + face,
            Outfit.Jail => jail + face,
            _ => own,
        };
    }

    // Which of the work clothes on the sheet a trade wears, or null for those with none of their own.
    private int? Trade(Role role)
        => role switch
        {
            Role.Student => 0,
            Role.Clerk or Role.Bartender => 1,
            Role.Cook => 2,
            Role.Officer => 3,
            Role.Priest => 4,
            Role.Mayor or Role.Councillor or Role.Banker => 5,
            Role.Doctor or Role.Nurse => 6,
            Role.Worker or Role.Mechanic => 7,
            Role.Teacher or Role.Librarian or Role.Reporter or Role.Host => 8,
            Role.Postal => 9,
            Role.Firefighter => 10,
            _ => null,
        };
}
