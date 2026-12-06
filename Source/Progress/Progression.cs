namespace Markwardt.CultManager;

/// <summary>
/// Raises the cult's reputation level once enough has been earned.
/// </summary>
internal interface IProgression
{
    /// <summary>
    /// Raised when a new level is reached.
    /// </summary>
    event Action<ReputationStep>? Advanced;

    /// <summary>
    /// Raised when the last level is filled and the town is taken.
    /// </summary>
    event Action? Won;

    /// <summary>
    /// Gets the level the cult is at.
    /// </summary>
    ReputationStep Current { get; }

    /// <summary>
    /// Advances if enough reputation has been earned.
    /// </summary>
    void Check();
}

/// <inheritdoc />
internal sealed class Progression(IGameSession session, IReputationCatalog levels, IReputation reputation, IDarkArts arts, INewsFeed news, ISignals signals) : IProgression
{
    /// <inheritdoc />
    public event Action<ReputationStep>? Advanced;

    /// <inheritdoc />
    public event Action? Won;

    /// <inheritdoc />
    public ReputationStep Current => levels.Step(session.State.Level);

    /// <inheritdoc />
    public void Check()
    {
        GameState state = session.State;
        // In the city the war can use up what a level asks for (the last rival gone, every district held), and a cult
        // must never be left with nothing it can do.
        bool spent = state.Locale == Locale.City && state.Level < levels.Climb.Count && Current.Sources.All(source => reputation.Exhausted(source.Deed));
        if (state.Finished || (state.Points < Current.Needed && !spent))
        {
            return;
        }

        if (state.Level >= levels.Climb.Count)
        {
            state.Finished = true;
            state.FinishedDay = state.Day;
            state.FinishedFaithful = state.Followers.Count();
            news.Post(state.Locale == Locale.City ? "The city is yours." : "Pine Valley is yours.", Tone.Omen);
            signals.Play(Cue.Stage);
            Won?.Invoke();
            return;
        }

        state.Level++;
        state.Points = 0;
        // The prophet grows into their name.
        arts.Grow();
        ReputationStep step = Current;
        news.Post($"{(state.Locale == Locale.City ? "Your standing in the city grows" : "Your reputation grows")}. Level {step.Level}: {step.Title}.", Tone.Omen);
        signals.Play(Cue.Stage);
        Advanced?.Invoke(step);
    }
}
