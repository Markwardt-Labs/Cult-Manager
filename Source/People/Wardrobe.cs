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
}

/// <inheritdoc />
internal sealed class Wardrobe(IGameSession session, ITimetable timetable) : IWardrobe
{
    // The rows of the people sheet, which its generator draws in this order. The first sixteen are faces.
    private readonly int faces = 16;
    private readonly int uniformed = 9;
    private readonly int own = 44;
    private readonly int home = 51;
    private readonly int night = 67;
    private readonly int sport = 83;
    private readonly int robe = 99;
    private readonly int armband = 115;
    private readonly int jail = 131;
    private readonly int office = 147;
    private readonly int mail = 155;
    private readonly int fire = 163;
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

    private int Row(Person person, Outfit outfit)
    {
        int face = person.Face;
        if (person.IsProphet || face >= faces)
        {
            return person.Look;
        }

        return outfit switch
        {
            Outfit.Work => Uniform(person.Role, face),
            Outfit.Home => home + face,
            Outfit.Night => night + face,
            Outfit.Sport => sport + face,
            Outfit.Robe => robe + face,
            Outfit.Armband => armband + face,
            Outfit.Jail => jail + face,
            _ => face < uniformed ? face : own + face - uniformed,
        };
    }

    // Most trades have a face drawn in their uniform; the rest dress one of the plain faces for theirs.
    private int Uniform(Role role, int face)
        => face >= uniformed ? face
            : role switch
            {
                Role.Teacher or Role.Librarian or Role.Reporter or Role.Host => office + face,
                Role.Postal => mail + face,
                Role.Firefighter => fire + face,
                _ => face,
            };
}
