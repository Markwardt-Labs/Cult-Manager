namespace Markwardt.CultManager;

/// <summary>
/// The tally of what the cult has done since its first day.
/// </summary>
internal interface IChronicle
{
    /// <summary>
    /// Gets the tally, one deed to a line, leaving out what has never happened.
    /// </summary>
    string Words { get; }
}

/// <inheritdoc />
internal sealed class Chronicle(IGameSession session) : IChronicle
{
    /// <inheritdoc />
    public string Words
    {
        get
        {
            GameState state = session.State;
            CultState cult = state.Cult;
            // A save from before the tally began still knows who is here now and who was given up.
            int given = state.People.Count(person => person.Gone);
            int joined = Math.Max(cult.Count(Counter.Joined), state.Followers.Count() + given);
            (string Deed, int Count)[] deeds =
            [
                ("Joined the faithful", joined),
                ("Left or were cast out", cult.Count(Counter.Departed)),
                ("Given to the dark", given),
                ("Arrests suffered", cult.Count(Counter.Arrests)),
                ("Meetings and vigils", cult.Count(Counter.Meetings) + cult.Count(Counter.Vigils)),
                ("Hours of petty crime", cult.Count(Counter.PettyCrimes)),
                ("Burglaries", cult.Count(Counter.Burglaries)),
                ("Fights with the police won", cult.Count(Counter.PoliceFightsWon)),
                ("Good works paid for", cult.Works.Count),
            ];
            return string.Join('\n', deeds.Where(deed => deed.Count > 0).Select(deed => $"{deed.Deed}: {deed.Count}").Prepend($"Days in the valley: {state.Day}"));
        }
    }
}
