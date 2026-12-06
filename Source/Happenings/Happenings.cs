namespace Markwardt.CultManager;

/// <summary>
/// Brings things to pass now and then, and carries out the prophet's answers.
/// </summary>
internal interface IHappenings
{
    /// <summary>
    /// Raised when something happens and waits for an answer.
    /// </summary>
    event Action? Arose;

    /// <summary>
    /// Gets what waits for an answer, or null.
    /// </summary>
    Happening? Waiting { get; }

    /// <summary>
    /// Gets the words for what waits, with its names filled in.
    /// </summary>
    string Story { get; }

    /// <summary>
    /// Lets an hour pass, in which something may happen.
    /// </summary>
    /// <param name="hour">The hour that began.</param>
    void Hour(int hour);

    /// <summary>
    /// Makes something happen now.
    /// </summary>
    /// <param name="kind">What.</param>
    /// <returns>Whether it could, which it cannot while something else waits.</returns>
    bool Raise(HappeningKind kind);

    /// <summary>
    /// Tells why an answer cannot be given.
    /// </summary>
    /// <param name="choice">The index of the answer.</param>
    /// <returns>The reason, or null if it can.</returns>
    string? Refusal(int choice);

    /// <summary>
    /// Gets the words on an answer's button, with what it costs and its chance.
    /// </summary>
    /// <param name="choice">The index of the answer.</param>
    /// <returns>The words.</returns>
    string Words(int choice);

    /// <summary>
    /// Answers what waits.
    /// </summary>
    /// <param name="choice">The index of the answer.</param>
    void Choose(int choice);
}

/// <inheritdoc />
internal sealed class Happenings(IGameSession session, IHappeningCatalog catalog, IBattlefield battlefield, INewsFeed news, ISignals signals, IDice dice) : IHappenings
{
    private readonly int firstLevel = 3;
    private readonly int shortest = 10 * 60;
    private readonly int longest = 20 * 60;
    private readonly int remembered = 8;
    private readonly int recent = 1;
    private readonly int favour = 3;

    /// <inheritdoc />
    public event Action? Arose;

    /// <inheritdoc />
    public Happening? Waiting => session.State.Happening is PendingHappening pending ? catalog.Get(pending.Kind) : null;

    /// <inheritdoc />
    public string Story
    {
        get
        {
            if (Waiting is not Happening waiting)
            {
                return string.Empty;
            }

            string name = Concerned?.Name ?? string.Empty;
            // How a follower will take it turns on their loyalty, which cannot be looked up while this waits.
            string standing = Concerned is { IsFollower: true } member ? $"\n\n{name}'s loyalty: {(int)member.Loyalty}%." : string.Empty;
            return session.State.Identity.Speak(waiting.Story).Replace("{name}", name) + standing;
        }
    }

    private Person? Concerned => session.State.Happening is { Person: >= 0 } pending ? session.State.People[pending.Person] : null;

    /// <inheritdoc />
    public void Hour(int hour)
    {
        GameState state = session.State;
        if (state.Happening is not null || state.Cult.ReputationLevel < firstLevel)
        {
            return;
        }

        if (state.NextHappening <= 0)
        {
            Schedule();
            return;
        }

        // Nothing comes knocking in the small hours, or in the middle of a fight.
        if (state.Minutes < state.NextHappening || hour is < 9 or > 21 || battlefield.Current is not null)
        {
            return;
        }

        List<(Happening Happening, int Subject)> possible = Possible();
        // Where there are too few to choose from, what happened longest ago comes round first.
        while (possible.Count == 0 && state.RecentHappenings.Count > 0)
        {
            state.RecentHappenings.RemoveAt(0);
            possible = Possible();
        }

        if (possible.Count == 0)
        {
            return;
        }

        // What suits how far the cult has come turns up more often than what it has outgrown.
        List<(Happening Happening, int Subject)> weighted = [.. possible];
        foreach ((Happening Happening, int Subject) entry in possible.Where(entry => state.Cult.ReputationLevel - entry.Happening.ReputationLevel <= recent))
        {
            weighted.AddRange(Enumerable.Repeat(entry, favour - 1));
        }

        (Happening chosen, int concerned) = weighted[dice.Range(0, weighted.Count - 1)];
        Begin(chosen, concerned);
    }

    /// <inheritdoc />
    public bool Raise(HappeningKind kind)
    {
        Happening happening = catalog.Get(kind);
        if (session.State.Happening is not null || happening.Subject() is not int subject)
        {
            return false;
        }

        Begin(happening, subject);
        return true;
    }

    /// <inheritdoc />
    public string? Refusal(int choice)
    {
        if (Waiting is not Happening waiting)
        {
            return "Nothing waits for an answer.";
        }

        HappeningChoice answer = waiting.Choices[choice];
        CultState cult = session.State.Cult;
        int funds = catalog.Scaled(answer.Funds);
        return cult.Funds < funds ? $"You need {funds.AsFunds}."
            : cult.Supplies < answer.Supplies ? $"You need {answer.Supplies}{Icon.Supplies.Glyph}."
            : null;
    }

    /// <inheritdoc />
    public string Words(int choice)
    {
        if (Waiting is not Happening waiting)
        {
            return string.Empty;
        }

        HappeningChoice answer = waiting.Choices[choice];
        string words = answer.Text;
        if (answer.Chance is { } chance)
        {
            string odds = $"{Math.Round(chance(Concerned) * 100)}%";
            words = words.EndsWith(')') ? $"{words[..^1]}, {odds})" : $"{words} ({odds})";
        }

        string[] costs = [answer.Funds > 0 ? catalog.Scaled(answer.Funds).AsFunds : string.Empty, answer.Supplies > 0 ? $"{answer.Supplies}{Icon.Supplies.Glyph}" : string.Empty];
        string cost = string.Join(", ", costs.Where(part => part.Length > 0));
        return cost.Length > 0 ? $"{words} ({cost})" : words;
    }

    /// <inheritdoc />
    public void Choose(int choice)
    {
        if (Waiting is not Happening waiting || Refusal(choice) is not null)
        {
            return;
        }

        HappeningChoice answer = waiting.Choices[choice];
        Person? concerned = Concerned;
        session.State.Cult.Funds -= catalog.Scaled(answer.Funds);
        session.State.Cult.Supplies -= answer.Supplies;
        session.State.Happening = null;
        session.State.Cult.Tally(Counter.Happenings);
        int before = session.State.Cult.Funds;
        (string words, Tone tone) = answer.Outcome(concerned);
        news.Post(session.State.Identity.Speak(words), tone, concerned?.Id ?? -1);
        Person marked = concerned ?? session.State.Prophet;
        signals.Show(marked, tone switch { Tone.Good => Bubble.Heart, Tone.Bad => Bubble.Anger, Tone.Omen => Bubble.Eye, _ => Bubble.Speech });
        signals.Show(tone switch { Tone.Good => EffectKind.Whisper, Tone.Bad => EffectKind.Smoke, Tone.Omen => EffectKind.Summon, _ => EffectKind.Whisper }, marked.Position);
        if (tone is Tone.Good or Tone.Bad)
        {
            signals.Play(tone == Tone.Good ? Cue.Success : Cue.Failure);
        }
        else if (session.State.Cult.Funds > before)
        {
            signals.Play(Cue.Coin);
        }
    }

    private List<(Happening Happening, int Subject)> Possible()
    {
        List<(Happening Happening, int Subject)> possible = [];
        GameState state = session.State;
        foreach (Happening happening in catalog.All.Where(happening => happening.ReputationLevel <= state.Cult.ReputationLevel && !state.RecentHappenings.Contains(happening.Kind)))
        {
            if (happening.Subject() is int subject)
            {
                possible.Add((happening, subject));
            }
        }

        return possible;
    }

    private void Begin(Happening happening, int subject)
    {
        GameState state = session.State;
        state.Happening = new PendingHappening { Kind = happening.Kind, Person = subject };
        state.RecentHappenings.Add(happening.Kind);
        if (state.RecentHappenings.Count > remembered)
        {
            state.RecentHappenings.RemoveAt(0);
        }

        Schedule();
        if (subject >= 0)
        {
            signals.Show(session.State.People[subject], Bubble.Exclaim);
        }

        signals.Play(Cue.Knock);
        Arose?.Invoke();
    }

    private void Schedule()
        => session.State.NextHappening = session.State.Minutes + dice.Range(shortest, longest);
}
