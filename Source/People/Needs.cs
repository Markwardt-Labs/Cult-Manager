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
    /// <param name="kind">The approach.</param>
    /// <returns>Whether it is.</returns>
    bool Meets(Person person, MissionKind kind);

    /// <summary>
    /// Gets how much further an approach goes with somebody.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="kind">The approach.</param>
    /// <returns>A factor of 1 or more.</returns>
    double Boost(Person person, MissionKind kind);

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
internal sealed class Needs(IGameSession session, IMissionCatalog catalog, IRecruiting recruiting) : INeeds
{
    private readonly double worth = 1.5;
    // A coffee is so small a gift that half again would still leave an ordinary meal the better choice.
    private readonly double cheer = 2.5;
    private readonly int confidant = 15;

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
    public bool Meets(Person person, MissionKind kind)
        => Of(person) switch
        {
            Need.Company => kind == MissionKind.Chat,
            Need.Warmth => kind == MissionKind.GiftCoffee,
            Need.Meal => kind == MissionKind.GiftMeal,
            Need.Keepsake => kind is MissionKind.GiftPresent or MissionKind.GiftLavish,
            _ => kind == MissionKind.Ritual,
        };

    /// <inheritdoc />
    public double Boost(Person person, MissionKind kind)
        => !Meets(person, kind) ? 1 : kind == MissionKind.GiftCoffee ? cheer : worth;

    /// <inheritdoc />
    public int Chatter(Person person)
        => recruiting.SmallTalk + (Of(person) == Need.Company ? confidant : 0);

    /// <inheritdoc />
    public Lack? Read(Person person)
    {
        (MissionKind approach, Lack lack) = Of(person) switch
        {
            Need.Company => (MissionKind.Chat, new Lack { Short = "Needs company", Story = "They have nobody to talk to.", Help = "A chat goes half as far again, and wins more trust than usual." }),
            Need.Warmth => (MissionKind.GiftCoffee, new Lack { Short = "Needs warmth", Story = "They could do with something warm.", Help = "A coffee goes two and a half times as far." }),
            Need.Meal => (MissionKind.GiftMeal, new Lack { Short = "Needs a meal", Story = "They have not eaten properly in days.", Help = "A hot meal goes half as far again." }),
            Need.Keepsake => (MissionKind.GiftPresent, new Lack { Short = "Needs to be noticed", Story = "They feel that nobody ever thinks of them.", Help = "A gift chosen with care goes half as far again." }),
            _ => (MissionKind.Ritual, new Lack { Short = "Needs meaning", Story = "They are looking for what it is all for.", Help = catalog.Get(MissionKind.Vigil).Stage <= session.State.Cult.Stage ? "Rites and vigils take hold half as fast again." : "Rites take hold half as fast again." }),
        };
        return catalog.Get(approach).Stage <= session.State.Cult.Stage ? lack : null;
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
