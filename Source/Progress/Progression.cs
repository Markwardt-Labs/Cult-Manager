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
internal sealed class Progression(IGameSession session, IReputationCatalog levels, IDarkArts arts, INewsFeed news, ISignals signals) : IProgression
{
    /// <inheritdoc />
    public event Action<ReputationStep>? Advanced;

    /// <inheritdoc />
    public event Action? Won;

    /// <inheritdoc />
    public ReputationStep Current => levels.Get(session.State.Cult.ReputationLevel);

    /// <inheritdoc />
    public void Check()
    {
        GameState state = session.State;
        if (state.Finished || state.Cult.Reputation < Current.Needed)
        {
            return;
        }

        if (state.Cult.ReputationLevel >= levels.All.Count)
        {
            state.Finished = true;
            state.FinishedDay = state.Day;
            state.FinishedFaithful = state.Followers.Count();
            news.Post("Pine Valley is yours.", Tone.Omen);
            signals.Play(Cue.Stage);
            Won?.Invoke();
            return;
        }

        state.Cult.ReputationLevel++;
        state.Cult.Reputation = 0;
        // The prophet grows into their name.
        arts.Grow();
        ReputationStep step = Current;
        news.Post($"Your reputation grows. Level {step.Level}: {step.Title}.", Tone.Omen);
        signals.Play(Cue.Stage);
        Advanced?.Invoke(step);
    }
}
