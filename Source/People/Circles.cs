namespace Markwardt.CultManager;

/// <summary>
/// Who lives and works beside whom, and what a follower among them is worth.
/// </summary>
internal interface ICircles
{
    /// <summary>
    /// Gets the people who share somebody's roof or workplace, housemates and the most open first.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>Their circle, empty for the prophet.</returns>
    IReadOnlyList<Person> Of(Person person);

    /// <summary>
    /// Gets the followers in somebody's circle who are free to speak for the cult.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The followers who are not in jail.</returns>
    IReadOnlyList<Person> Vouchers(Person person);

    /// <summary>
    /// Gets how much further trust and rites go with somebody because of who vouches.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>A factor of 1 or more.</returns>
    double Sway(Person person);

    /// <summary>
    /// Says how one person knows another.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="other">Somebody in their circle.</param>
    /// <returns>Words that follow the other's name.</returns>
    string Tie(Person person, Person other);

    /// <summary>
    /// Has a new follower name a couple of the strangers close to them.
    /// </summary>
    /// <param name="joiner">Who has just joined.</param>
    void Introduce(Person joiner);
}

/// <inheritdoc />
internal sealed class Circles(IGameSession session, IJournal journal) : ICircles
{
    private readonly double worth = 0.2;
    private readonly int heard = 2;
    private readonly int introduced = 2;

    /// <inheritdoc />
    public IReadOnlyList<Person> Of(Person person)
        => person.IsProphet
            ? []
            : [.. session.State.People
                .Where(other => Close(person, other))
                .OrderByDescending(other => other.Home == person.Home)
                .ThenByDescending(other => other.Susceptibility)
                .ThenBy(other => other.Id)];

    /// <inheritdoc />
    public IReadOnlyList<Person> Vouchers(Person person)
        => person.IsProphet
            ? []
            : [.. session.State.People
                .Where(other => other.IsFollower && other.JailedUntil <= session.State.Minutes && Close(person, other))
                .OrderByDescending(other => other.Home == person.Home)];

    /// <inheritdoc />
    public double Sway(Person person)
        => 1 + (worth * Math.Min(heard, Vouchers(person).Count));

    /// <inheritdoc />
    public string Tie(Person person, Person other)
        => other.Home == person.Home ? "shares their roof" : Camped(person, other) ? "camps beside them" : "works with them";

    /// <inheritdoc />
    public void Introduce(Person joiner)
    {
        List<Person> named = [.. Of(joiner).Where(other => !other.Known && !other.IsFollower).Take(introduced)];
        if (named.Count == 0)
        {
            return;
        }

        foreach (Person person in named)
        {
            person.Known = true;
        }

        journal.Write($"{joiner.Name} tells you about {string.Join(" and ", named.Select(person => person.Name))}.", Tone.Good, named[0].Id);
    }

    private bool Close(Person person, Person other)
        => other.Id != person.Id && !other.IsProphet && !other.Gone && (other.Home == person.Home || Camped(person, other) || (person.Work >= 0 && other.Work == person.Work));

    // A tent sleeps one, so it is the camp that is the household.
    private bool Camped(Person person, Person other)
        => session.Town.Sites[person.Home].Kind == SiteKind.Tent && session.Town.Sites[other.Home].Kind == SiteKind.Tent;
}
