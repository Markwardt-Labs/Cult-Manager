namespace Markwardt.CultManager;

/// <summary>
/// What the cult has done since its first day.
/// </summary>
internal interface IChronicle
{
    /// <summary>
    /// Gets the tally, one deed to a line, leaving out what has never happened.
    /// </summary>
    string Words { get; }

    /// <summary>
    /// Gets how the town came to be the cult's: by the Final Rite, by the mayor's chair or by the crowds.
    /// </summary>
    string Conquest { get; }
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
                ("Businesses and offices run", state.Controlled.Count()),
                ("Places paying protection", cult.Protected.Count),
                ("Officials blackmailed", cult.Blackmailed.Count),
                ("Billboards raised", cult.Billboards.Count),
                ("Precincts stormed", cult.Count(Counter.PrecinctStormed)),
                ("Midnight rites", cult.Count(Counter.Rituals)),
                ("Curses laid", cult.Count(Counter.Hexes)),
                ("Strange callers answered", cult.Count(Counter.Happenings)),
                ("Pamphlet runs", cult.Count(Counter.PamphletRuns)),
                ("Hours of begging", cult.Count(Counter.Begs)),
                ("Gifts given", cult.Count(Counter.Gifts)),
                ("Relics taken", cult.Relics.Count),
                ("Depths of dark magic", cult.DarkLevel),
            ];
            return string.Join('\n', deeds.Where(deed => deed.Count > 0).Select(deed => $"{deed.Deed}: {deed.Count}").Prepend($"Days in the {(state.Locale == Locale.City ? "city" : "valley")}: {state.Day}"));
        }
    }

    /// <inheritdoc />
    public string Conquest
    {
        get
        {
            GameState state = session.State;
            int day = state.FinishedDay > 0 ? state.FinishedDay : state.Day;
            if (state.Locale == Locale.City)
            {
                int destroyed = state.Conquest.Rivals.Count(rival => rival.Destroyed);
                return $"On day {day} the last of the city's leaders knelt in the old cathedral, and the bells rang for {state.Identity.Name}.\n\n{destroyed} rival cults are ash, the secret order is broken, and every district answers to you.\n\nThe lights of the city go on, and not one of them is a stranger's.";
            }

            int faithful = state.FinishedFaithful > 0 ? state.FinishedFaithful : state.Followers.Count();
            (string opening, string after) = state.Cult.Count(Counter.FinalRites) > 0
                ? ($"On day {day} the sky above Pine Valley opened its eye, and the town did not look away.", "The mayor kneels. The radio repeats your words.")
                : state.Cult.ElectionWon
                    ? ($"On day {day} Pine Valley swore in its new mayor, and the oath was one you wrote.", "The council votes as one. The radio repeats your words.")
                    : ($"On day {day} the square filled with the faithful, and nobody in Pine Valley was left to say no.", "The mayor steps aside. The radio repeats your words.");
            return $"{opening}\n\n{after} {faithful} of the faithful load their cars before dawn.\n\nBeyond the hills the city is still awake: a million souls who have never heard of {state.Identity.Name}.";
        }
    }
}
