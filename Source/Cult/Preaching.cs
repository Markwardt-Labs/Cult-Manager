namespace Markwardt.CultManager;

/// <summary>
/// Speaking to many at once.
/// </summary>
internal interface IPreaching
{
    /// <summary>
    /// Gets the outsiders in and around a place, the most open first.
    /// </summary>
    /// <param name="site">The place.</param>
    /// <param name="most">How many at most.</param>
    /// <returns>Them.</returns>
    List<Person> Audience(int site, int most);

    /// <summary>
    /// Learns who some people are, warms them to the prophet and sways what they think of the cult.
    /// </summary>
    /// <param name="people">Who hears.</param>
    /// <param name="amount">How much is said.</param>
    /// <param name="bubble">What rises over each, if anything.</param>
    /// <param name="limit">The most trust it can build, or the limit of small talk.</param>
    /// <returns>How many heard.</returns>
    int Preach(IEnumerable<Person> people, double amount, Bubble? bubble = null, double? limit = null);

    /// <summary>
    /// Sways what people think of the cult.
    /// </summary>
    /// <param name="people">Who.</param>
    /// <param name="amount">How much.</param>
    void Sway(IEnumerable<Person> people, double amount);
}

/// <inheritdoc />
internal sealed class Preaching(ICrowds crowds, IRecruiting recruiting, ISignals signals) : IPreaching
{
    /// <inheritdoc />
    public List<Person> Audience(int site, int most)
        => [.. crowds.Near(site).Where(person => !person.IsFollower && !person.IsProphet && person.Activity != Activity.Sleeping).OrderByDescending(person => person.Susceptibility).Take(most)];

    /// <inheritdoc />
    public int Preach(IEnumerable<Person> people, double amount, Bubble? bubble = null, double? limit = null)
    {
        List<Person> listeners = [.. people.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone)];
        foreach (Person person in listeners)
        {
            if (bubble is Bubble shown)
            {
                signals.Show(person, shown);
            }

            recruiting.Reveal(person);
            recruiting.Warm(person, amount, limit ?? recruiting.SmallTalk);
        }

        Sway(listeners, amount);
        return listeners.Count;
    }

    /// <inheritdoc />
    public void Sway(IEnumerable<Person> people, double amount)
    {
        foreach (Person person in people.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone))
        {
            person.Opinion = Math.Min(100, person.Opinion + (amount * Math.Max(0.35, person.Susceptibility)));
        }
    }
}
