namespace Markwardt.CultManager;

/// <summary>
/// Moves the cult from stage to stage as objectives are met.
/// </summary>
internal interface IProgression
{
    /// <summary>
    /// Raised when a new stage begins.
    /// </summary>
    event Action<Stage>? Advanced;

    /// <summary>
    /// Raised when the last stage is done and the town is taken.
    /// </summary>
    event Action? Won;

    /// <summary>
    /// Gets the stage under way.
    /// </summary>
    Stage Current { get; }

    /// <summary>
    /// Advances if every objective is met.
    /// </summary>
    void Check();
}

/// <inheritdoc />
internal sealed class Progression(IGameSession session, IStageCatalog stages, IJournal journal, ISignals signals) : IProgression
{
    /// <inheritdoc />
    public event Action<Stage>? Advanced;

    /// <inheritdoc />
    public event Action? Won;

    /// <inheritdoc />
    public Stage Current => stages.Get(session.State.Cult.Stage);

    /// <inheritdoc />
    public void Check()
    {
        GameState state = session.State;
        if (state.Finished || !Current.Objectives.All(objective => objective.Met(state)))
        {
            return;
        }

        if (state.Cult.Stage >= stages.All.Count)
        {
            state.Finished = true;
            state.FinishedDay = state.Day;
            state.FinishedFaithful = state.Followers.Count();
            signals.Play(Cue.Stage);
            Won?.Invoke();
            return;
        }

        state.Cult.Stage++;
        Stage stage = Current;
        // Something to begin with, as each new resource comes into view.
        state.Cult.Pamphlets += stage.Reveals.Contains(Feature.Pamphlets) ? 20 : 0;
        state.Cult.Supplies += stage.Reveals.Contains(Feature.Supplies) ? 4 : 0;
        journal.Write($"A new stage: {stage.Title}.", Tone.Omen);
        signals.Play(Cue.Stage);
        Advanced?.Invoke(stage);
    }
}
