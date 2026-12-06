namespace Markwardt.CultManager;

/// <summary>
/// The shortcuts of cheat mode, which a setting turns on: instant resources, followers and reputation for trying
/// out the later game.
/// </summary>
internal interface ICheats
{
    /// <summary>
    /// Gets whether cheat mode is on.
    /// </summary>
    bool Enabled { get; }

    /// <summary>
    /// Gets what a shortcut does, in a few words.
    /// </summary>
    /// <param name="cheat">The shortcut.</param>
    /// <returns>The words, as they would be said on the button.</returns>
    string Words(Cheat cheat);

    /// <summary>
    /// Gets why a shortcut cannot be used now, or null.
    /// </summary>
    /// <param name="cheat">The shortcut.</param>
    /// <returns>The reason, or null if it can.</returns>
    string? Refusal(Cheat cheat);

    /// <summary>
    /// Uses a shortcut, if it can be used.
    /// </summary>
    /// <param name="cheat">The shortcut.</param>
    void Use(Cheat cheat);
}

/// <inheritdoc />
internal sealed class Cheats(IPreferenceStore preferences, IGameSession session, IProgression progression, IReputationCatalog levels, IFlock flock, INewsFeed news) : ICheats
{
    private readonly int money = 100000;
    private readonly int goods = 100;
    private readonly int strange = 50;
    private readonly int recruits = 5;

    /// <inheritdoc />
    public bool Enabled => preferences.Current.Cheats;

    /// <inheritdoc />
    public string Words(Cheat cheat)
        => cheat switch
        {
            Cheat.Funds => $"{money.AsFunds}",
            Cheat.Supplies => $"+{goods}{Icon.Supplies.Glyph}",
            Cheat.Pamphlets => $"+{goods}{Icon.Pamphlets.Glyph}",
            Cheat.Essence => $"+{strange}{Icon.Essence.Glyph}",
            Cheat.Heat => $"No {Icon.Heat.Glyph}",
            Cheat.Opinion => $"Full {Icon.Support.Glyph}",
            Cheat.Recruit => $"+{recruits} {Icon.Followers.Glyph}",
            Cheat.Loyalty => "Full loyalty",
            Cheat.Level => "Next level",
            Cheat.Conquer => session.State.Level <= levels.Valley ? "Take the town" : "Take the city",
            _ => "Find out everything",
        };

    /// <inheritdoc />
    public string? Refusal(Cheat cheat)
    {
        GameState state = session.State;
        return !Enabled ? "Cheat mode is off."
            : cheat is Cheat.Level or Cheat.Conquer && state.Finished ? "Already taken."
            : cheat == Cheat.Recruit && flock.Count >= flock.Capacity ? "There is no room for more."
            : cheat == Cheat.Reveal && state.Locale != Locale.City ? "Only the city has anything to find out."
            : null;
    }

    /// <inheritdoc />
    public void Use(Cheat cheat)
    {
        if (Refusal(cheat) is not null)
        {
            return;
        }

        GameState state = session.State;
        CultState cult = state.Cult;
        switch (cheat)
        {
            case Cheat.Funds:
                cult.Funds += money;
                break;
            case Cheat.Supplies:
                cult.Supplies += goods;
                break;
            case Cheat.Pamphlets:
                cult.Pamphlets += goods;
                break;
            case Cheat.Essence:
                cult.Essence += strange;
                break;
            case Cheat.Heat:
                cult.Heat = 0;
                break;
            case Cheat.Opinion:
                foreach (Person person in state.People.Where(person => !person.IsProphet && !person.Gone))
                {
                    person.Opinion = 100;
                }

                break;
            case Cheat.Recruit:
                foreach (Person person in state.People.Where(person => !person.IsProphet && !person.IsFollower && !person.Gone && person.Role != Role.Officer).Take(recruits))
                {
                    if (flock.Count >= flock.Capacity)
                    {
                        break;
                    }

                    flock.Join(person);
                }

                break;
            case Cheat.Loyalty:
                foreach (Person person in state.Followers)
                {
                    person.Loyalty = 100;
                }

                break;
            case Cheat.Level:
                Advance();
                break;
            case Cheat.Conquer:
                bool town = state.Level <= levels.Valley;
                for (int step = 0; step < 40 && !state.Finished && (!town || state.Level <= levels.Valley); step++)
                {
                    Advance();
                }

                break;
            default:
                foreach (RivalState rival in state.Conquest.Rivals)
                {
                    rival.Known = true;
                    rival.HomeKnown = true;
                }

                state.Conquest.OrderKnown = true;
                break;
        }

        news.Post($"Cheat: {Words(cheat)}.", Tone.Omen);
    }

    private void Advance()
    {
        GameState state = session.State;
        state.Points = Math.Max(state.Points, progression.Current.Needed);
        progression.Check();
    }
}
