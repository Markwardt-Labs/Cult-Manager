namespace Markwardt.CultManager;

/// <summary>
/// What each person lacks. It follows from the town's seed and who they are, so it is never saved.
/// </summary>
internal interface INeeds
{
    /// <summary>
    /// Gets what somebody lacks most.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The need.</returns>
    Need Of(Person person);

    /// <summary>
    /// Tells whether an approach is the one somebody needs.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="approach">The approach.</param>
    /// <returns>Whether it is.</returns>
    bool Meets(Person person, Approach approach);

    /// <summary>
    /// Gets how much further an approach goes with somebody.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="approach">The approach.</param>
    /// <returns>A factor of 1 or more.</returns>
    double Boost(Person person, Approach approach);

    /// <summary>
    /// Gets how much faster rites and vigils take hold of somebody.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>A factor of 1 or more.</returns>
    double Devotion(Person person);

    /// <summary>
    /// Gets the trust small talk can reach with somebody.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The most trust.</returns>
    int Chatter(Person person);

    /// <summary>
    /// Gets what somebody lacks in words, once the cult has learned a way to give it.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The words, or null while nothing can be done about it.</returns>
    Lack? Read(Person person);
}

/// <inheritdoc />
internal sealed class Needs(IGameSession session, IDutyCatalog duties, IMissionCatalog missions, IRecruiting recruiting, IHoldings holdings) : INeeds
{
    private readonly double worth = 1.5;
    // A coffee is so small a gift that half again would still leave an ordinary meal the better choice.
    private readonly double cheer = 2.5;
    private readonly int confidant = 15;
    private readonly int regular = 10;

    /// <inheritdoc />
    public Need Of(Person person)
    {
        // Nobody lacks what the cult could not yet offer people of their sort.
        Need[] likely = person.Role switch
        {
            Role.Drifter => [Need.Meal, Need.Warmth, Need.Company],
            Role.Retiree => [Need.Company, Need.Warmth, Need.Meaning],
            Role.Student => [Need.Meal, Need.Meaning, Need.Company],
            _ => person.Wealth >= 4 ? [Need.Keepsake, Need.Meaning] : [Need.Warmth, Need.Company, Need.Keepsake, Need.Meaning],
        };
        return likely[Hash(session.State.Seed, person.Id) % (uint)likely.Length];
    }

    /// <inheritdoc />
    public bool Meets(Person person, Approach approach)
        => Of(person) switch
        {
            Need.Company => approach == Approach.Talk,
            Need.Warmth => approach == Approach.Coffee,
            Need.Meal => approach == Approach.Meal,
            Need.Keepsake => approach is Approach.Present or Approach.Lavish,
            _ => false,
        };

    /// <inheritdoc />
    public double Boost(Person person, Approach approach)
        => !Meets(person, approach) ? 1 : approach == Approach.Coffee ? cheer : worth;

    /// <inheritdoc />
    public double Devotion(Person person)
        => Of(person) == Need.Meaning ? worth : 1;

    /// <inheritdoc />
    public int Chatter(Person person)
        => recruiting.SmallTalk + (Of(person) == Need.Company ? confidant : 0) + (holdings.Controls(SiteKind.Cafe) ? regular : 0);

    /// <inheritdoc />
    public Lack? Read(Person person)
    {
        int vigil = missions.Get(MissionKind.Vigil).ReputationLevel;
        (int level, Lack lack) = Of(person) switch
        {
            Need.Company => (duties.Get(Approach.Coffee).ReputationLevel, new Lack { Short = "Needs company", Story = "They have nobody to talk to.", Help = "Talk goes half as far again, and wins more trust than usual." }),
            Need.Warmth => (duties.Get(Approach.Coffee).ReputationLevel, new Lack { Short = "Needs warmth", Story = "They could do with something warm.", Help = "Coffee goes two and a half times as far." }),
            Need.Meal => (duties.Get(Approach.Meal).ReputationLevel, new Lack { Short = "Needs a meal", Story = "They have not eaten properly in days.", Help = "Meals go half as far again." }),
            Need.Keepsake => (duties.Get(Approach.Present).ReputationLevel, new Lack { Short = "Needs to be noticed", Story = "They feel that nobody ever thinks of them.", Help = "Presents chosen with care go half as far again." }),
            _ => (duties.Get(DutyKind.Rite).ReputationLevel, new Lack { Short = "Needs meaning", Story = "They are looking for what it is all for.", Help = vigil <= session.State.Cult.ReputationLevel ? "Rites and vigils take hold half as fast again." : "Rites take hold half as fast again." }),
        };
        return level <= session.State.Cult.ReputationLevel ? lack : null;
    }

    private uint Hash(int seed, int id)
    {
        unchecked
        {
            uint h = ((uint)seed * 2654435761u) + ((uint)id * 668265263u) + 374761393u;
            h = (h ^ (h >> 15)) * 1274126177u;
            return h ^ (h >> 16);
        }
    }
}
